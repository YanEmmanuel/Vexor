using System.Text.Json;
using Vexor.Abstractions;
using Vexor.Domain.Conversation;
using Vexor.Domain.Intent;
using Vexor.Domain.Semantics;

namespace Vexor.AI;

public sealed class EmbeddedLlmClarificationQuestionGenerator : IClarificationQuestionGenerator
{
    private readonly ModelManager _modelManager;
    private readonly IEmbeddedTextGenerator _textGenerator;
    private readonly IClarificationQuestionGenerator _fallback;

    public EmbeddedLlmClarificationQuestionGenerator(
        ModelManager modelManager,
        IEmbeddedTextGenerator textGenerator,
        IClarificationQuestionGenerator? fallback = null)
    {
        _modelManager = modelManager;
        _textGenerator = textGenerator;
        _fallback = fallback ?? new FallbackClarificationQuestionGenerator();
    }

    public async Task<string> GenerateQuestionAsync(
        ConversationState state,
        MissingIntentField missingField,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var modelPath = await _modelManager.EnsureModelAsync(cancellationToken);
            var response = await _textGenerator.GenerateAsync(
                modelPath,
                BuildPrompt(state, missingField),
                cancellationToken);

            var question = ExtractQuestion(response);
            return !IsUsableQuestion(state, question)
                ? await _fallback.GenerateQuestionAsync(state, missingField, cancellationToken)
                : question;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return await _fallback.GenerateQuestionAsync(state, missingField, cancellationToken);
        }
    }

    private static string BuildPrompt(ConversationState state, MissingIntentField missingField)
    {
        var payload = JsonSerializer.Serialize(new
        {
            language = state.Language,
            missingField = missingField.FieldId,
            reason = missingField.Reason,
            goalKind = missingField.GoalKind,
            options = missingField.Options,
            parameters = missingField.Parameters,
            intent = state.CurrentIntent
        });

        return """
               <|im_start|>system
               You create one short clarification question for Vexor, a task-oriented media assistant.
               Use the user's language exactly.
               Never output ffmpeg commands.
               Never output shell commands.
               Never explain anything.
               Ask only one direct question.
               Keep it under 16 words when possible.
               Prefer natural phrasing like "Qual vídeo você quer usar?" or "Which video do you want to use?"
               Avoid robotic wording like "clarify the selected input path" or "recommended path".
               Output only the question text.
               <|im_end|>
               <|im_start|>user
               Generate a clarification question for this pending field:
               """ + Environment.NewLine + payload + Environment.NewLine + """
               <|im_end|>
               <|im_start|>assistant
               """;
    }

    private static string ExtractQuestion(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value
            .Trim()
            .Trim('`', '"', '\'')
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .FirstOrDefault()?
            .Trim() ?? string.Empty;
    }

    private static bool IsUsableQuestion(ConversationState state, string question)
    {
        if (string.IsNullOrWhiteSpace(question))
        {
            return false;
        }

        var normalized = question.Trim();

        if (normalized.Length > 120 ||
            normalized.Contains("clarify", StringComparison.OrdinalIgnoreCase) ||
            normalized.Contains("recommended path", StringComparison.OrdinalIgnoreCase) ||
            normalized.Contains("selected input", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var isPortuguese = string.Equals(state.Language, "pt-BR", StringComparison.OrdinalIgnoreCase);

        if (isPortuguese &&
            (normalized.Contains("Which ", StringComparison.OrdinalIgnoreCase) ||
             normalized.Contains("What ", StringComparison.OrdinalIgnoreCase) ||
             normalized.Contains("Do you want", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        if (!isPortuguese &&
            (normalized.Contains("Qual ", StringComparison.OrdinalIgnoreCase) ||
             normalized.Contains("Você ", StringComparison.OrdinalIgnoreCase) ||
             normalized.Contains("Prefere", StringComparison.OrdinalIgnoreCase)))
        {
            return false;
        }

        return normalized.EndsWith("?", StringComparison.Ordinal);
    }

    private sealed class FallbackClarificationQuestionGenerator : IClarificationQuestionGenerator
    {
        public Task<string> GenerateQuestionAsync(
            ConversationState state,
            MissingIntentField missingField,
            CancellationToken cancellationToken = default)
        {
            var isPortuguese = string.Equals(state.Language, "pt-BR", StringComparison.OrdinalIgnoreCase);

            var question = missingField.FieldId switch
            {
                ConversationFieldIds.InputPath => isPortuguese
                    ? "Qual vídeo você quer usar?"
                    : "Which video do you want to use?",
                ConversationFieldIds.SelectedInputPath => isPortuguese
                    ? "Encontrei vários vídeos. Qual você quer usar?"
                    : "I found multiple videos. Which one do you want to use?",
                ConversationFieldIds.PlatformPreset => isPortuguese
                    ? BuildPlatformQuestion("Você quer", " ou ", missingField.Options)
                    : BuildPlatformQuestion("Do you want", " or ", missingField.Options),
                ConversationFieldIds.TrimRange => isPortuguese
                    ? "De qual momento até qual momento você quer cortar?"
                    : "What time range should be trimmed?",
                ConversationFieldIds.CropStrategy => isPortuguese
                    ? "Prefere cortar as laterais ou adicionar barras?"
                    : "Do you want to crop the sides or add padding?",
                ConversationFieldIds.SubtitleMode => isPortuguese
                    ? "Você quer a legenda queimada no vídeo ou como faixa selecionável?"
                    : "Do you want the subtitles burned in or as a selectable track?",
                ConversationFieldIds.ColorFilterStyle => isPortuguese
                    ? $"Qual visual de cor você quer: {string.Join(", ", ResolveColorOptions(missingField.Options))}?"
                    : $"Which color look do you want: {string.Join(", ", ResolveColorOptions(missingField.Options))}?",
                _ => isPortuguese
                    ? "Qual informação está faltando?"
                    : "What information is missing?"
            };

            return Task.FromResult(question);
        }

        private static string BuildPlatformQuestion(string prefix, string separator, IReadOnlyList<string> options)
        {
            var displayOptions = options
                .Select(SocialPlatformAliasResolver.GetDisplayName)
                .ToArray();

            return displayOptions.Length >= 2
                ? $"{prefix} {string.Join(separator, displayOptions)}?"
                : $"{prefix}{(separator == " ou " ? " TikTok ou Instagram Reels?" : " TikTok or Instagram Reels?")}";
        }

        private static IReadOnlyList<string> ResolveColorOptions(IReadOnlyList<string> options)
        {
            return options.Count == 0
                ? SemanticMediaCatalog.ColorFilterOptions.Select(SemanticMediaCatalog.GetColorFilterDisplayName).ToArray()
                : options;
        }
    }
}
