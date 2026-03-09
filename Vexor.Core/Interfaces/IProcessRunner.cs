using Vexor.Execution;

namespace Vexor.Abstractions;

public interface IProcessRunner
{
    Task<ProcessRunResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        Func<string, Task>? standardOutputHandler = null,
        Func<string, Task>? standardErrorHandler = null,
        CancellationToken cancellationToken = default);
}
