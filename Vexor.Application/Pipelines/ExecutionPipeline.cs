using Vexor.Abstractions;
using Vexor.Conversation;
using Vexor.Domain.Conversation;
using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.IntentParsing;
using Vexor.Models;

namespace Vexor.Application.Pipelines;

public sealed class ExecutionPipeline
{
    private sealed class InlineExecutionStepRunner : IExecutionStepRunner
    {
        public static InlineExecutionStepRunner Instance { get; } = new();

        public Task<T> RunAsync<T>(string message, Func<Task<T>> action)
        {
            return action();
        }
    }

    private readonly IIntentParser _intentParser;
    private readonly IIntentClarifier _intentClarifier;
    private readonly IIntentEnricher _intentEnricher;
    private readonly IIntentValidator _intentValidator;
    private readonly IFileValidator _fileValidator;
    private readonly IMediaProbe _mediaProbe;
    private readonly ICapabilityResolver _capabilityResolver;
    private readonly IExecutionPlanComposer _executionPlanComposer;
    private readonly IFfmpegCommandBuilder _commandBuilder;
    private readonly ICommandExecutor _commandExecutor;

    public ExecutionPipeline(
        IIntentParser intentParser,
        IIntentClarifier intentClarifier,
        IIntentEnricher intentEnricher,
        IIntentValidator intentValidator,
        IFileValidator fileValidator,
        IMediaProbe mediaProbe,
        ICapabilityResolver capabilityResolver,
        IExecutionPlanComposer executionPlanComposer,
        IFfmpegCommandBuilder commandBuilder,
        ICommandExecutor commandExecutor)
    {
        _intentParser = intentParser;
        _intentClarifier = intentClarifier;
        _intentEnricher = intentEnricher;
        _intentValidator = intentValidator;
        _fileValidator = fileValidator;
        _mediaProbe = mediaProbe;
        _capabilityResolver = capabilityResolver;
        _executionPlanComposer = executionPlanComposer;
        _commandBuilder = commandBuilder;
        _commandExecutor = commandExecutor;
    }

    public async Task<ExecutionPipelineResult> PrepareAsync(
        ExecutionPipelineRequest request,
        IExecutionStepRunner? stepRunner = null,
        CancellationToken cancellationToken = default)
    {
        stepRunner ??= InlineExecutionStepRunner.Instance;

        var parseResult = await stepRunner.RunAsync(
            "Interpreting your request...",
            () => _intentParser.ParseAsync(request.Instruction, cancellationToken));

        if (!parseResult.IsSuccess || parseResult.Intent is null)
        {
            return ExecutionPipelineResult.Failure(2, "Parsing Failed", parseResult.Errors, parseResult);
        }

        var semanticViability = await stepRunner.RunAsync(
            "Validating semantic viability...",
            () => Task.FromResult(_intentValidator.ValidateSemanticViability(parseResult.Intent)));

        if (!semanticViability.IsValid || semanticViability.Value is null)
        {
            return ExecutionPipelineResult.Failure(
                2,
                "Intent Validation Failed",
                semanticViability.Errors,
                parseResult,
                intent: parseResult.Intent);
        }

        var clarificationState = _intentClarifier.Start(semanticViability.Value, request.Instruction);
        var clarificationAttempts = 0;

        while (clarificationState.MissingFields.Count > 0)
        {
            if (!request.InteractiveMode || request.ResolveClarificationAsync is null)
            {
                return ExecutionPipelineResult.Failure(
                    2,
                    "Clarification Required",
                    BuildClarificationErrors(clarificationState),
                    parseResult,
                    clarificationState,
                    clarificationState.CurrentIntent);
            }

            if (clarificationAttempts >= request.MaxClarificationAttempts)
            {
                return ExecutionPipelineResult.Failure(
                    2,
                    "Clarification Failed",
                    BuildClarificationErrors(clarificationState),
                    parseResult,
                    clarificationState,
                    clarificationState.CurrentIntent);
            }

            var prompt = await _intentClarifier.GetNextPromptAsync(clarificationState, cancellationToken);

            if (prompt is null)
            {
                break;
            }

            var answer = await request.ResolveClarificationAsync(prompt, cancellationToken);
            var clarificationResult = _intentClarifier.ApplyAnswer(clarificationState, prompt, answer);
            clarificationAttempts++;

            if (!clarificationResult.IsValid || clarificationResult.Value is null)
            {
                if (request.OnClarificationErrorAsync is not null)
                {
                    await request.OnClarificationErrorAsync(
                        "Clarification Failed",
                        clarificationResult.Errors,
                        cancellationToken);
                    continue;
                }

                return ExecutionPipelineResult.Failure(
                    2,
                    "Clarification Failed",
                    clarificationResult.Errors,
                    parseResult,
                    clarificationState,
                    clarificationState.CurrentIntent);
            }

            clarificationState = clarificationResult.Value;
        }

        var enrichedIntent = await stepRunner.RunAsync(
            "Resolving sensible defaults...",
            () => Task.FromResult(_intentEnricher.Enrich(
                clarificationState.CurrentIntent,
                request.Instruction,
                parseResult.Confidence)));

        var intentValidation = await stepRunner.RunAsync(
            "Validating execution readiness...",
            () => Task.FromResult(_intentValidator.ValidateExecutionReadiness(enrichedIntent)));

        if (!intentValidation.IsValid || intentValidation.Value is null)
        {
            return ExecutionPipelineResult.Failure(
                2,
                "Intent Validation Failed",
                intentValidation.Errors,
                parseResult,
                clarificationState,
                enrichedIntent);
        }

        var fileValidation = await stepRunner.RunAsync(
            "Checking files and semantic parameters...",
            () => Task.FromResult(_fileValidator.Validate(intentValidation.Value)));

        if (!fileValidation.IsValid || fileValidation.Value is null)
        {
            return ExecutionPipelineResult.Failure(
                2,
                "File Validation Failed",
                fileValidation.Errors,
                parseResult,
                clarificationState,
                intentValidation.Value);
        }

        var warnings = new List<string>();
        var finalizedIntent = fileValidation.Value;
        var probeInput = finalizedIntent.GetAllInputPaths().FirstOrDefault();
        MediaProfile? mediaProfile = null;

        if (!string.IsNullOrWhiteSpace(probeInput))
        {
            var probeResult = await stepRunner.RunAsync(
                "Inspecting input media with ffprobe...",
                () => _mediaProbe.ProbeAsync(probeInput, cancellationToken));

            if (!probeResult.IsValid || probeResult.Value is null)
            {
                if (RequiresProbe(finalizedIntent))
                {
                    return ExecutionPipelineResult.Failure(
                        2,
                        "Media Probe Failed",
                        probeResult.Errors,
                        parseResult,
                        clarificationState,
                        finalizedIntent);
                }

                warnings.AddRange(probeResult.Errors);
            }
            else
            {
                var capabilityResult = await stepRunner.RunAsync(
                    "Resolving media capabilities...",
                    () => Task.FromResult(_capabilityResolver.Resolve(finalizedIntent, probeResult.Value)));

                if (!capabilityResult.IsValid)
                {
                    return ExecutionPipelineResult.Failure(
                        2,
                        "Capability Resolution Failed",
                        capabilityResult.Errors,
                        parseResult,
                        clarificationState,
                        finalizedIntent,
                        warnings);
                }

                mediaProfile = capabilityResult.Value;
            }
        }

        var planningResult = await stepRunner.RunAsync(
            "Composing the execution plan...",
            () => _executionPlanComposer.ComposeAsync(finalizedIntent, mediaProfile, cancellationToken));

        if (!planningResult.IsValid || planningResult.Value is null)
        {
            return ExecutionPipelineResult.Failure(
                2,
                "Planning Failed",
                planningResult.Errors,
                parseResult,
                clarificationState,
                finalizedIntent,
                warnings);
        }

        var builtCommand = await stepRunner.RunAsync(
            "Building the final FFmpeg command...",
            () => Task.FromResult(_commandBuilder.Build(planningResult.Value)));

        return ExecutionPipelineResult.Success(
            parseResult,
            clarificationState,
            finalizedIntent,
            mediaProfile,
            planningResult.Value,
            builtCommand,
            warnings);
    }

    public Task<CommandExecutionResult> ExecuteAsync(
        ExecutionPipelineResult pipelineResult,
        IProgress<CommandProgressUpdate>? progress = null,
        CancellationToken cancellationToken = default)
    {
        if (pipelineResult.BuiltCommand is null)
        {
            return Task.FromResult(new CommandExecutionResult
            {
                ExitCode = 1,
                ErrorMessage = "Execution pipeline did not produce a command."
            });
        }

        return _commandExecutor.ExecuteAsync(
            pipelineResult.BuiltCommand,
            pipelineResult.MediaProfile?.Duration,
            progress,
            cancellationToken);
    }

    private static bool RequiresProbe(MediaIntent intent)
    {
        return intent.Goals.Any(goal =>
            string.Equals(goal.Kind, IntentGoalKinds.ReframeSocial, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(goal.Kind, IntentGoalKinds.ReduceSize, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(goal.Kind, IntentGoalKinds.ConcatClips, StringComparison.OrdinalIgnoreCase));
    }

    private static IReadOnlyList<string> BuildClarificationErrors(ConversationState state)
    {
        var isPortuguese = string.Equals(state.Language, "pt-BR", StringComparison.OrdinalIgnoreCase);
        var errors = new List<string>
        {
            isPortuguese
                ? "A execucao precisa de uma pequena clarificacao, mas o modo interativo esta desativado."
                : "Execution needs a short clarification, but interactive mode is disabled."
        };

        errors.AddRange(state.MissingFields.Select(field =>
        {
            var question = TemplateClarificationQuestionGenerator.BuildQuestion(state.Language, field);

            if (field.Options.Count == 0)
            {
                return question;
            }

            return $"{question} Options: {string.Join(", ", field.Options)}";
        }));

        return errors;
    }
}
