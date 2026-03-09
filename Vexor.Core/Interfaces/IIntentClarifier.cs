using Vexor.Domain.Conversation;
using Vexor.Domain.Intent;
using Vexor.Validation;

namespace Vexor.Abstractions;

public interface IIntentClarifier
{
    ConversationState Start(MediaIntent intent, string instruction);

    Task<ClarificationPrompt?> GetNextPromptAsync(
        ConversationState state,
        CancellationToken cancellationToken = default);

    ValidationResult<ConversationState> ApplyAnswer(
        ConversationState state,
        ClarificationPrompt prompt,
        string answer);
}
