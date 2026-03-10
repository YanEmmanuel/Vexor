using Vexor.Abstractions;
using Vexor.AI;
using Vexor.Application.Pipelines;
using Vexor.Cli;
using Vexor.Cli.Interaction;
using Vexor.Conversation;
using Vexor.Execution;
using Vexor.IntentParsing;
using Vexor.IntentResolution;
using Vexor.Planning;
using Vexor.Planning.GoalPlanners;
using Vexor.Validation;

var cliResult = CliArgumentParser.Parse(args);

if (!cliResult.IsValid || cliResult.Value is null)
{
    TerminalUi.ShowErrors(cliResult.Errors);
    TerminalUi.ShowUsage(CliArgumentParser.GetUsage());
    return 1;
}

var cliOptions = cliResult.Value;

if (cliOptions.ShowHelp)
{
    TerminalUi.RenderBanner();
    TerminalUi.ShowUsage(CliArgumentParser.GetUsage());
    return 0;
}

var intentValidator = new MediaIntentValidator();
var intentEnricher = new IntentEnricher();
var fileValidator = new FileValidator(new LocalFileSystem());
var commandBuilder = new FfmpegCommandBuilder();
var processRunner = new ProcessRunner();
var mediaProbe = new FfprobeMediaProbe(processRunner);
var capabilityResolver = new CapabilityResolver();
var planner = new ExecutionPlanComposer(
[
    new TrimTimePlanner(),
    new CropFramePlanner(),
    new ResizePlanner(),
    new ReframeSocialPlanner(),
    new ReduceSizePlanner(),
    new ExtractAudioPlanner(),
    new ConvertFormatPlanner(),
    new MuteAudioPlanner(),
    new CreateGifPlanner(),
    new GenerateThumbnailPlanner(),
    new ConcatClipsPlanner(),
    new BurnSubtitlesPlanner(),
    new AttachSubtitlesPlanner(),
    new AddSubtitlesPlanner(),
    new ApplyColorFilterPlanner(),
    new AdvancedFfmpegPlanner()
]);
var commandExecutor = new CommandExecutor(processRunner);
using var modelDownloadClient = new HttpClient();
using var embeddedTextGenerator = new LlamaSharpTextGenerator();
var modelManager = new ModelManager(modelDownloadClient);
var clarificationQuestionGenerator = new EmbeddedLlmClarificationQuestionGenerator(modelManager, embeddedTextGenerator);
var intentClarifier = new IntentClarifier(clarificationQuestionGenerator);

IIntentParser hybridParser = new HybridIntentParser(
    new RuleBasedIntentParser(),
    new EmbeddedLlmIntentParser(modelManager, embeddedTextGenerator));

var pipeline = new ExecutionPipeline(
    hybridParser,
    intentClarifier,
    intentEnricher,
    intentValidator,
    fileValidator,
    mediaProbe,
    capabilityResolver,
    planner,
    commandBuilder,
    commandExecutor);

var stepRunner = new TerminalExecutionStepRunner();
var interactiveMode = !cliOptions.NonInteractive && !Console.IsInputRedirected;

if (cliOptions.LaunchShell)
{
    if (!interactiveMode)
    {
        TerminalUi.ShowErrors(
            [
                "Interactive shell mode requires a TTY. Pass an instruction explicitly when running non-interactive."
            ]);
        TerminalUi.ShowUsage(CliArgumentParser.GetUsage());
        return 1;
    }

    TerminalUi.RenderBanner();
    TerminalUi.ShowShellIntro();

    while (true)
    {
        var instruction = TerminalUi.AskShellInstruction().Trim();

        if (string.IsNullOrWhiteSpace(instruction))
        {
            continue;
        }

        if (string.Equals(instruction, "exit", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(instruction, "quit", StringComparison.OrdinalIgnoreCase))
        {
            return 0;
        }

        if (string.Equals(instruction, "help", StringComparison.OrdinalIgnoreCase))
        {
            TerminalUi.ShowUsage(CliArgumentParser.GetUsage());
            continue;
        }

        await ExecuteInstructionAsync(
            instruction,
            cliOptions,
            interactiveMode,
            pipeline,
            stepRunner,
            continueOnFailure: true);
    }
}

TerminalUi.RenderBanner();
return await ExecuteInstructionAsync(
    cliOptions.Instruction,
    cliOptions,
    interactiveMode,
    pipeline,
    stepRunner,
    continueOnFailure: false);

static async Task<int> ExecuteInstructionAsync(
    string instruction,
    CliOptions cliOptions,
    bool interactiveMode,
    ExecutionPipeline pipeline,
    TerminalExecutionStepRunner stepRunner,
    bool continueOnFailure)
{
    var pipelineResult = await pipeline.PrepareAsync(
        new ExecutionPipelineRequest
        {
            Instruction = instruction,
            InteractiveMode = interactiveMode,
            ResolveClarificationAsync = interactiveMode ? ConsoleClarificationHandler.ResolveAsync : null,
            OnClarificationErrorAsync = interactiveMode ? ConsoleClarificationHandler.ReportFailureAsync : null
        },
        stepRunner);

    if (!pipelineResult.IsSuccess ||
        pipelineResult.ParseResult is null ||
        pipelineResult.Intent is null ||
        pipelineResult.ExecutionPlan is null ||
        pipelineResult.BuiltCommand is null)
    {
        TerminalUi.ShowErrors(
            pipelineResult.Errors,
            pipelineResult.FailureTitle ?? "Pipeline Failed");

        if (continueOnFailure)
        {
            return 0;
        }

        return pipelineResult.ExitCode == 0 ? 2 : pipelineResult.ExitCode;
    }

    if (pipelineResult.Warnings.Count > 0)
    {
        TerminalUi.ShowWarnings(pipelineResult.Warnings, "Pipeline Warning");
    }

    TerminalUi.ShowPlan(
        pipelineResult.ParseResult,
        pipelineResult.Intent,
        pipelineResult.MediaProfile,
        pipelineResult.ExecutionPlan,
        pipelineResult.BuiltCommand);

    if (cliOptions.DryRun)
    {
        TerminalUi.ShowDryRunNotice();
        return 0;
    }

    if (!cliOptions.Yes && !TerminalUi.ConfirmExecution())
    {
        TerminalUi.ShowCancelled();
        return 0;
    }

    var executionResult = await TerminalUi.RunCommandAsync(
        "Running FFmpeg...",
        pipelineResult.MediaProfile?.Duration,
        progress => pipeline.ExecuteAsync(pipelineResult, progress));

    TerminalUi.ShowExecutionOutput(executionResult);

    if (!executionResult.Success)
    {
        if (!string.IsNullOrWhiteSpace(executionResult.ErrorMessage))
        {
            TerminalUi.ShowErrors([executionResult.ErrorMessage], "Execution Failed");
        }

        if (continueOnFailure)
        {
            return 0;
        }

        return executionResult.ExitCode == 0 ? 1 : executionResult.ExitCode;
    }

    TerminalUi.ShowExecutionSuccess();
    return 0;
}
