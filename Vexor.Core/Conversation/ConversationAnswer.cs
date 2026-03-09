namespace Vexor.Domain.Conversation;

public sealed class ConversationAnswer
{
    public string FieldId { get; init; } = string.Empty;

    public string Question { get; init; } = string.Empty;

    public string Response { get; init; } = string.Empty;

    public bool WasAccepted { get; init; }
}
