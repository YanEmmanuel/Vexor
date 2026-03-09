using Vexor.AI;
using Vexor.Domain.Conversation;
using Vexor.Domain.Intent;
using Vexor.Tests.TestDoubles;

namespace Vexor.Tests;

public sealed class EmbeddedLlmClarificationQuestionGeneratorTests
{
    [Fact]
    public async Task GenerateQuestionAsync_ReturnsQuestionFromEmbeddedModel()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();
        var generator = new EmbeddedLlmClarificationQuestionGenerator(
            harness.ModelManager,
            new StubEmbeddedTextGenerator("Qual vídeo você quer usar?"));

        var question = await generator.GenerateQuestionAsync(
            new ConversationState
            {
                Language = "pt-BR",
                CurrentIntent = new MediaIntent
                {
                    Goals =
                    [
                        new IntentGoal
                        {
                            Kind = IntentGoalKinds.ReduceSize
                        }
                    ]
                }
            },
            new MissingIntentField
            {
                FieldId = ConversationFieldIds.InputPath,
                Reason = "missing_input_path"
            });

        Assert.Equal("Qual vídeo você quer usar?", question);
    }

    [Fact]
    public async Task GenerateQuestionAsync_FallsBackToNaturalTemplateWhenModelQuestionIsRobotic()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();
        var generator = new EmbeddedLlmClarificationQuestionGenerator(
            harness.ModelManager,
            new StubEmbeddedTextGenerator("Can you clarify the path to the selected input?"));

        var question = await generator.GenerateQuestionAsync(
            new ConversationState
            {
                Language = "pt-BR",
                CurrentIntent = new MediaIntent
                {
                    Goals =
                    [
                        new IntentGoal
                        {
                            Kind = IntentGoalKinds.ReduceSize
                        }
                    ]
                }
            },
            new MissingIntentField
            {
                FieldId = ConversationFieldIds.InputPath,
                Reason = "missing_input_path"
            });

        Assert.Equal("Qual vídeo você quer usar?", question);
    }
}
