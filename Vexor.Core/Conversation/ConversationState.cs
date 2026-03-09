using Vexor.Domain.Intent;

namespace Vexor.Domain.Conversation;

public sealed class ConversationState
{
    public string OriginalInstruction { get; init; } = string.Empty;

    public MediaIntent CurrentIntent { get; init; } = new();

    public string Language { get; init; } = "en";

    public IReadOnlyList<MissingIntentField> MissingFields { get; init; } = Array.Empty<MissingIntentField>();

    public string? LastQuestion { get; init; }

    public IReadOnlyList<ConversationAnswer> PreviousAnswers { get; init; } = Array.Empty<ConversationAnswer>();
}
