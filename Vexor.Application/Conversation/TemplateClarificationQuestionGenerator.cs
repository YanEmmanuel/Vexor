using Vexor.Abstractions;
using Vexor.Domain.Conversation;
using Vexor.Domain.Semantics;

namespace Vexor.Conversation;

public sealed class TemplateClarificationQuestionGenerator : IClarificationQuestionGenerator
{
    public Task<string> GenerateQuestionAsync(
        ConversationState state,
        MissingIntentField missingField,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(BuildQuestion(state.Language, missingField));
    }

    public static string BuildQuestion(string language, MissingIntentField missingField)
    {
        var isPortuguese = string.Equals(language, "pt-BR", StringComparison.OrdinalIgnoreCase);

        return missingField.FieldId switch
        {
            ConversationFieldIds.InputPath => isPortuguese
                ? "Qual vídeo você quer usar?"
                : "Which video do you want to use?",
            ConversationFieldIds.SelectedInputPath => isPortuguese
                ? "Encontrei vários vídeos. Qual você quer usar?"
                : "I found multiple videos. Which one do you want to use?",
            ConversationFieldIds.PlatformPreset => isPortuguese
                ? BuildPlatformQuestion("Você prefere", " ou ", missingField)
                : BuildPlatformQuestion("Do you want", " or ", missingField),
            ConversationFieldIds.TrimRange => isPortuguese
                ? "De qual momento até qual momento você quer cortar?"
                : "What time range should be trimmed?",
            ConversationFieldIds.CropStrategy => isPortuguese
                ? "Prefere cortar as laterais ou adicionar barras?"
                : "Do you want to crop the sides or add padding?",
            ConversationFieldIds.SubtitleMode => isPortuguese
                ? "Você quer a legenda queimada no vídeo ou como faixa selecionável?"
                : "Do you want the subtitles burned in or as a selectable track?",
            ConversationFieldIds.ColorFilterStyle => BuildColorFilterQuestion(missingField, isPortuguese),
            _ => isPortuguese
                ? "Qual informação está faltando para continuar?"
                : "What information is missing so I can continue?"
        };
    }

    private static string BuildPlatformQuestion(string prefix, string separator, MissingIntentField missingField)
    {
        var options = missingField.Options
            .Select(Vexor.Domain.Intent.SocialPlatformAliasResolver.GetDisplayName)
            .ToArray();

        return options.Length >= 2
            ? $"{prefix} {string.Join(separator, options)}?"
            : $"{prefix}{(separator == " ou " ? " TikTok ou Instagram Reels?" : " TikTok or Instagram Reels?")}";
    }

    private static string BuildColorFilterQuestion(MissingIntentField missingField, bool isPortuguese)
    {
        var styles = missingField.Options.Count == 0
            ? SemanticMediaCatalog.ColorFilterOptions.Select(SemanticMediaCatalog.GetColorFilterDisplayName).ToArray()
            : missingField.Options.ToArray();

        return isPortuguese
            ? $"Qual visual de cor você quer: {string.Join(", ", styles)}?"
            : $"Which color look do you want: {string.Join(", ", styles)}?";
    }
}
