using Vexor.Conversation;
using Vexor.Domain.Conversation;

namespace Vexor.Tests;

public sealed class LanguageAwarePromptTests
{
    [Fact]
    public void BuildQuestion_UsesShortNaturalPortuguesePrompts()
    {
        var question = TemplateClarificationQuestionGenerator.BuildQuestion(
            "pt-BR",
            new MissingIntentField
            {
                FieldId = ConversationFieldIds.PlatformPreset,
                Options = ["TikTok", "Instagram Reels"]
            });

        Assert.Equal("Você prefere TikTok ou Instagram Reels?", question);
    }

    [Fact]
    public void BuildQuestion_UsesShortNaturalEnglishPrompts()
    {
        var question = TemplateClarificationQuestionGenerator.BuildQuestion(
            "en",
            new MissingIntentField
            {
                FieldId = ConversationFieldIds.InputPath
            });

        Assert.Equal("Which video do you want to use?", question);
    }
}
