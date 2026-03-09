namespace Vexor.Domain.Conversation;

public sealed class ClarificationPrompt
{
    public MissingIntentField Field { get; init; } = new();

    public string Question { get; init; } = string.Empty;

    public IReadOnlyList<string> Options { get; init; } = Array.Empty<string>();
}
