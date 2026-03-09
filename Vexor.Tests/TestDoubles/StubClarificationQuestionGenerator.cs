using Vexor.Abstractions;
using Vexor.Domain.Conversation;

namespace Vexor.Tests.TestDoubles;

internal sealed class StubClarificationQuestionGenerator : IClarificationQuestionGenerator
{
    private readonly Func<ConversationState, MissingIntentField, string> _questionFactory;

    public StubClarificationQuestionGenerator(Func<ConversationState, MissingIntentField, string>? questionFactory = null)
    {
        _questionFactory = questionFactory ?? ((_, field) => $"Question for {field.FieldId}");
    }

    public int CallCount { get; private set; }

    public Task<string> GenerateQuestionAsync(
        ConversationState state,
        MissingIntentField missingField,
        CancellationToken cancellationToken = default)
    {
        CallCount++;
        return Task.FromResult(_questionFactory(state, missingField));
    }
}
