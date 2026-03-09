using Vexor.Abstractions;
using Vexor.Models;

namespace Vexor.Execution;

public sealed class CommandExecutor : ICommandExecutor
{
    private readonly IProcessRunner _processRunner;

    public CommandExecutor(IProcessRunner processRunner)
    {
        _processRunner = processRunner;
    }

    public async Task<CommandExecutionResult> ExecuteAsync(
        BuiltCommand command,
        TimeSpan? expectedDuration = null,
        IProgress<CommandProgressUpdate>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _processRunner.RunAsync(
            command.FileName,
            command.Arguments,
            standardErrorHandler: line =>
            {
                if (progress is not null &&
                    FfmpegProgressParser.TryParse(line, expectedDuration, out var update))
                {
                    progress.Report(update);
                }

                return Task.CompletedTask;
            },
            cancellationToken: cancellationToken);

        return new CommandExecutionResult
        {
            ExitCode = result.ExitCode,
            StandardOutput = result.StandardOutput,
            StandardError = result.StandardError,
            ErrorMessage = result.ErrorMessage
        };
    }
}
