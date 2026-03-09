using Vexor.Domain.Conversation;

namespace Vexor.Abstractions;

public interface IClarificationQuestionGenerator
{
    Task<string> GenerateQuestionAsync(
        ConversationState state,
        MissingIntentField missingField,
        CancellationToken cancellationToken = default);
}
