using Vexor.Application.Pipelines;

namespace Vexor.Cli;

public sealed class TerminalExecutionStepRunner : IExecutionStepRunner
{
    public Task<T> RunAsync<T>(string message, Func<Task<T>> action)
    {
        return TerminalUi.RunStepAsync(message, action);
    }
}
