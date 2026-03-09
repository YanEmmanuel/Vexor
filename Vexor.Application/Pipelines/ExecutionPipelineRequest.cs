using Vexor.Domain.Conversation;

namespace Vexor.Application.Pipelines;

public sealed class ExecutionPipelineRequest
{
    public required string Instruction { get; init; }

    public bool InteractiveMode { get; init; }

    public int MaxClarificationAttempts { get; init; } = 6;

    public Func<ClarificationPrompt, CancellationToken, Task<string>>? ResolveClarificationAsync { get; init; }

    public Func<string, IReadOnlyList<string>, CancellationToken, Task>? OnClarificationErrorAsync { get; init; }
}
