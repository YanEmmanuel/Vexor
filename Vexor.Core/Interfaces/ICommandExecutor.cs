using Vexor.Models;

namespace Vexor.Abstractions;

public interface ICommandExecutor
{
    Task<CommandExecutionResult> ExecuteAsync(
        BuiltCommand command,
        TimeSpan? expectedDuration = null,
        IProgress<CommandProgressUpdate>? progress = null,
        CancellationToken cancellationToken = default);
}
