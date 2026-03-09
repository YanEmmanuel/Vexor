namespace Vexor.Domain.Conversation;

public sealed class MissingIntentField
{
    public string FieldId { get; init; } = string.Empty;

    public string Reason { get; init; } = string.Empty;

    public string? GoalKind { get; init; }

    public string? Description { get; init; }

    public IReadOnlyList<string> Options { get; init; } = Array.Empty<string>();

    public IReadOnlyDictionary<string, string?> Parameters { get; init; } = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
}
