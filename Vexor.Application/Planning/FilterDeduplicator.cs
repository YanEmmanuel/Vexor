namespace Vexor.Planning;

internal static class FilterDeduplicator
{
    public static CollectionNormalizationResult Deduplicate(IReadOnlyList<string> filters, string chainName)
    {
        var normalized = new List<string>(filters.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var removedKinds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var filter in filters)
        {
            var candidate = NormalizeFilter(filter);

            if (string.IsNullOrWhiteSpace(candidate))
            {
                continue;
            }

            if (seen.Add(candidate))
            {
                normalized.Add(candidate);
                continue;
            }

            removedKinds.Add(GetFilterKind(candidate));
        }

        return new CollectionNormalizationResult(
            normalized,
            BuildNotes(chainName, removedKinds));
    }

    private static IReadOnlyList<string> BuildNotes(string chainName, IReadOnlySet<string> removedKinds)
    {
        if (removedKinds.Count == 0)
        {
            return Array.Empty<string>();
        }

        if (removedKinds.Count == 1)
        {
            var kind = removedKinds.First();
            return
            [
                string.IsNullOrWhiteSpace(kind)
                    ? $"Duplicate {chainName} filter removed during plan normalization."
                    : $"Duplicate {kind} filter removed during plan normalization."
            ];
        }

        return
        [
            $"Duplicate {chainName} filters removed during plan normalization: {string.Join(", ", removedKinds.OrderBy(value => value, StringComparer.OrdinalIgnoreCase))}."
        ];
    }

    private static string NormalizeFilter(string filter)
    {
        return filter.Trim();
    }

    private static string GetFilterKind(string filter)
    {
        var separatorIndex = filter.IndexOf('=');
        return separatorIndex <= 0 ? string.Empty : filter[..separatorIndex].Trim();
    }
}
