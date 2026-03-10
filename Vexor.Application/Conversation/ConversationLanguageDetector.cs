using System.Text.RegularExpressions;

namespace Vexor.Conversation;

internal static partial class ConversationLanguageDetector
{
    [GeneratedRegex("\\b(?:quero|faz|esse|video|v[íi]deo|ficar|bom|postar|cortar|converter|qual|prefere|usar|formato|para|com|sem|de|até|ate|laterais|barras|arquivo|legenda|filtro|cor|deixa|leve|tanto\\s+faz|qualquer\\s+um|em\\s+p[ée])\\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PortugueseCueRegex();

    [GeneratedRegex("\\b(?:want|make|video|trim|convert|which|prefer|use|format|for|with|without|file|subtitle|filter|color|lighter|either\\s+is\\s+fine|any\\s+is\\s+fine|whichever\\s+works|social[\\s-]?media|short[\\s-]?form)\\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex EnglishCueRegex();

    public static string Detect(string instruction)
    {
        var portugueseScore = PortugueseCueRegex().Matches(instruction).Count;
        var englishScore = EnglishCueRegex().Matches(instruction).Count;

        if (portugueseScore == 0 && englishScore == 0)
        {
            return "en";
        }

        return portugueseScore >= englishScore ? "pt-BR" : "en";
    }
}
