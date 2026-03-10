namespace Vexor.Domain.Semantics;

public static class SemanticMediaCatalog
{
    public const string SubtitleModeBurn = "burn";
    public const string SubtitleModeAttach = "attach";

    public const string ColorStyleVivid = "vivid";
    public const string ColorStyleWarm = "warm";
    public const string ColorStyleCool = "cool";
    public const string ColorStyleNoir = "noir";
    public const string ColorStyleVintage = "vintage";

    public static readonly IReadOnlyList<string> SubtitleModeOptions =
    [
        SubtitleModeBurn,
        SubtitleModeAttach
    ];

    public static readonly IReadOnlyList<string> ColorFilterOptions =
    [
        ColorStyleVivid,
        ColorStyleWarm,
        ColorStyleCool,
        ColorStyleNoir,
        ColorStyleVintage
    ];

    public static string GetSubtitleModeDisplayName(string mode)
    {
        return NormalizeSubtitleMode(mode) switch
        {
            SubtitleModeBurn => "burn",
            SubtitleModeAttach => "selectable track",
            _ => mode
        };
    }

    public static string GetColorFilterDisplayName(string style)
    {
        return NormalizeColorStyle(style) switch
        {
            ColorStyleVivid => "vivid",
            ColorStyleWarm => "cinematic warm",
            ColorStyleCool => "cool",
            ColorStyleNoir => "black and white",
            ColorStyleVintage => "vintage",
            _ => style
        };
    }

    public static string? NormalizeSubtitleMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim().ToLowerInvariant();

        if (normalized.Contains("burn", StringComparison.Ordinal) ||
            normalized.Contains("queim", StringComparison.Ordinal) ||
            normalized.Contains("hard", StringComparison.Ordinal) ||
            normalized.Contains("embed", StringComparison.Ordinal))
        {
            return SubtitleModeBurn;
        }

        if (normalized.Contains("attach", StringComparison.Ordinal) ||
            normalized.Contains("soft", StringComparison.Ordinal) ||
            normalized.Contains("track", StringComparison.Ordinal) ||
            normalized.Contains("faixa", StringComparison.Ordinal) ||
            normalized.Contains("selecion", StringComparison.Ordinal) ||
            normalized.Contains("mux", StringComparison.Ordinal))
        {
            return SubtitleModeAttach;
        }

        return normalized switch
        {
            SubtitleModeBurn => SubtitleModeBurn,
            SubtitleModeAttach => SubtitleModeAttach,
            _ => null
        };
    }

    public static string? NormalizeColorStyle(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim().ToLowerInvariant();

        if (normalized.Contains("vivid", StringComparison.Ordinal) ||
            normalized.Contains("vibrant", StringComparison.Ordinal) ||
            normalized.Contains("vibrante", StringComparison.Ordinal) ||
            normalized.Contains("pop", StringComparison.Ordinal))
        {
            return ColorStyleVivid;
        }

        if (normalized.Contains("warm", StringComparison.Ordinal) ||
            normalized.Contains("quente", StringComparison.Ordinal) ||
            normalized.Contains("cinematic", StringComparison.Ordinal) ||
            normalized.Contains("cinemat", StringComparison.Ordinal))
        {
            return ColorStyleWarm;
        }

        if (normalized.Contains("cool", StringComparison.Ordinal) ||
            normalized.Contains("cold", StringComparison.Ordinal) ||
            normalized.Contains("frio", StringComparison.Ordinal))
        {
            return ColorStyleCool;
        }

        if (normalized.Contains("noir", StringComparison.Ordinal) ||
            normalized.Contains("black", StringComparison.Ordinal) ||
            normalized.Contains("white", StringComparison.Ordinal) ||
            normalized.Contains("preto", StringComparison.Ordinal) ||
            normalized.Contains("branco", StringComparison.Ordinal) ||
            normalized.Contains("mono", StringComparison.Ordinal))
        {
            return ColorStyleNoir;
        }

        if (normalized.Contains("vintage", StringComparison.Ordinal) ||
            normalized.Contains("retro", StringComparison.Ordinal))
        {
            return ColorStyleVintage;
        }

        return null;
    }

    public static string GetColorFilterExpression(string style)
    {
        return NormalizeColorStyle(style) switch
        {
            ColorStyleVivid => "eq=contrast=1.12:brightness=0.02:saturation=1.35",
            ColorStyleWarm => "eq=contrast=1.08:brightness=0.03:saturation=1.12,colorbalance=rs=0.05:gs=0.02:bs=-0.03",
            ColorStyleCool => "eq=contrast=1.05:brightness=-0.01:saturation=1.08,colorbalance=rs=-0.03:gs=0.00:bs=0.06",
            ColorStyleNoir => "hue=s=0,eq=contrast=1.18:brightness=-0.02",
            ColorStyleVintage => "eq=contrast=0.95:brightness=0.03:saturation=0.78,colorbalance=rs=0.08:gs=0.03:bs=-0.05",
            _ => string.Empty
        };
    }

    public static string GetColorFilterSummary(string style)
    {
        return NormalizeColorStyle(style) switch
        {
            ColorStyleVivid => "Boost contrast and saturation for a punchier image.",
            ColorStyleWarm => "Add a warmer cinematic grade with slight contrast lift.",
            ColorStyleCool => "Push the image toward cooler blue tones.",
            ColorStyleNoir => "Convert to high-contrast black and white.",
            ColorStyleVintage => "Create a softer retro look with warmer highlights.",
            _ => "Apply a color-styling filter chain."
        };
    }
}
