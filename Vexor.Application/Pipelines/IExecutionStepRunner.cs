namespace Vexor.Application.Pipelines;

public interface IExecutionStepRunner
{
    Task<T> RunAsync<T>(string message, Func<Task<T>> action);
}
