namespace Vexor.Domain.Planning;

public sealed class ExecutionInput
{
    public string Path { get; init; } = string.Empty;

    public IReadOnlyList<string> Options { get; init; } = Array.Empty<string>();
}
