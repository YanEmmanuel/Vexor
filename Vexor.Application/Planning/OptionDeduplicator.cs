namespace Vexor.Planning;

internal static class OptionDeduplicator
{
    private static readonly IReadOnlySet<string> RepeatableOptions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "-map",
        "-metadata",
        "-disposition"
    };

    public static CollectionNormalizationResult Deduplicate(IReadOnlyList<string> tokens, string category)
    {
        var entries = Parse(tokens);
        var lastOccurrenceByKey = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index];

            if (string.IsNullOrWhiteSpace(entry.Key) || entry.IsRepeatable)
            {
                continue;
            }

            lastOccurrenceByKey[entry.Key] = index;
        }

        var normalized = new List<string>(tokens.Count);
        var removedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index < entries.Count; index++)
        {
            var entry = entries[index];

            if (!string.IsNullOrWhiteSpace(entry.Key) &&
                !entry.IsRepeatable &&
                lastOccurrenceByKey.TryGetValue(entry.Key, out var lastIndex) &&
                lastIndex != index)
            {
                removedKeys.Add(entry.Key);
                continue;
            }

            normalized.Add(entry.Token);

            if (entry.Value is not null)
            {
                normalized.Add(entry.Value);
            }
        }

        return new CollectionNormalizationResult(
            normalized,
            BuildNotes(category, removedKeys));
    }

    private static IReadOnlyList<string> BuildNotes(string category, IReadOnlySet<string> removedKeys)
    {
        if (removedKeys.Count == 0)
        {
            return Array.Empty<string>();
        }

        return
        [
            $"Normalized repeated {category} options to their final values: {string.Join(", ", removedKeys.OrderBy(value => value, StringComparer.OrdinalIgnoreCase))}."
        ];
    }

    private static List<ParsedOptionEntry> Parse(IReadOnlyList<string> tokens)
    {
        var entries = new List<ParsedOptionEntry>(tokens.Count);

        for (var index = 0; index < tokens.Count; index++)
        {
            var token = tokens[index];

            if (!LooksLikeOption(token))
            {
                entries.Add(new ParsedOptionEntry(string.Empty, token, null, false));
                continue;
            }

            var hasValue = index + 1 < tokens.Count && !LooksLikeOption(tokens[index + 1]);
            var value = hasValue ? tokens[++index] : null;
            entries.Add(new ParsedOptionEntry(
                token,
                token,
                value,
                RepeatableOptions.Contains(token)));
        }

        return entries;
    }

    private static bool LooksLikeOption(string token)
    {
        return !string.IsNullOrWhiteSpace(token) &&
               token.Length > 1 &&
               token[0] == '-' &&
               !char.IsDigit(token[1]);
    }

    private sealed record ParsedOptionEntry(
        string Key,
        string Token,
        string? Value,
        bool IsRepeatable);
}
