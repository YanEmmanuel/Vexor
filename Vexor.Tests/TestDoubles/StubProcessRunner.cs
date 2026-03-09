using Vexor.Abstractions;
using Vexor.Execution;

namespace Vexor.Tests.TestDoubles;

internal sealed class StubProcessRunner : IProcessRunner
{
    private readonly ProcessRunResult _result;
    private readonly IReadOnlyList<string> _standardErrorLines;

    public StubProcessRunner(ProcessRunResult result, IReadOnlyList<string>? standardErrorLines = null)
    {
        _result = result;
        _standardErrorLines = standardErrorLines ?? Array.Empty<string>();
    }

    public Task<ProcessRunResult> RunAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        Func<string, Task>? standardOutputHandler = null,
        Func<string, Task>? standardErrorHandler = null,
        CancellationToken cancellationToken = default)
    {
        if (standardErrorHandler is not null)
        {
            foreach (var line in _standardErrorLines)
            {
                standardErrorHandler(line).GetAwaiter().GetResult();
            }
        }

        return Task.FromResult(_result);
    }
}
