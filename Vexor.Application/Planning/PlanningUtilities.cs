using System.Globalization;
using Vexor.Domain.Intent;
using Vexor.Domain.Media;

namespace Vexor.Planning;

internal static class PlanningUtilities
{
    public static string NormalizeKey(string? value)
    {
        return NormalizeValue(value)?.ToLowerInvariant() ?? string.Empty;
    }

    public static string? NormalizeValue(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        if ((trimmed.StartsWith('"') && trimmed.EndsWith('"')) ||
            (trimmed.StartsWith('\'') && trimmed.EndsWith('\'')))
        {
            trimmed = trimmed[1..^1];
        }

        return trimmed.Trim();
    }

    public static string BuildOutputPath(string inputPath, string? suffix, string extension)
    {
        var directory = Path.GetDirectoryName(inputPath);
        var fileName = Path.GetFileNameWithoutExtension(inputPath);
        var normalizedSuffix = string.IsNullOrWhiteSpace(suffix) ? string.Empty : $"_{suffix.Trim('_')}";
        var outputFileName = $"{fileName}{normalizedSuffix}.{extension.TrimStart('.')}";
        return string.IsNullOrWhiteSpace(directory)
            ? outputFileName
            : Path.Combine(directory, outputFileName);
    }

    public static bool TryParseResolution(string value, out int? width, out int? height)
    {
        width = null;
        height = null;

        var normalized = NormalizeKey(value);

        if (normalized.EndsWith('p') && int.TryParse(normalized[..^1], out var targetHeight))
        {
            height = targetHeight;
            return true;
        }

        var parts = normalized.Split('x', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length == 2 &&
            int.TryParse(parts[0], out var parsedWidth) &&
            int.TryParse(parts[1], out var parsedHeight))
        {
            width = parsedWidth;
            height = parsedHeight;
            return true;
        }

        return false;
    }

    public static bool TryParseAspectRatio(string? value, out int widthRatio, out int heightRatio)
    {
        widthRatio = 0;
        heightRatio = 0;

        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var parts = value.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length != 2 ||
            !int.TryParse(parts[0], out widthRatio) ||
            !int.TryParse(parts[1], out heightRatio) ||
            widthRatio <= 0 ||
            heightRatio <= 0)
        {
            widthRatio = 0;
            heightRatio = 0;
            return false;
        }

        return true;
    }

    public static string FormatTimestamp(string value)
    {
        return TimeSpan.TryParse(value, CultureInfo.InvariantCulture, out var timeSpan)
            ? $"{(int)timeSpan.TotalHours:00}:{timeSpan.Minutes:00}:{timeSpan.Seconds:00}"
            : value;
    }

    public static string FormatSeconds(TimeSpan value)
    {
        if (Math.Abs(value.TotalSeconds % 1) < 0.001d)
        {
            return ((int)value.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        }

        return value.TotalSeconds.ToString("0.###", CultureInfo.InvariantCulture);
    }

    public static string BuildScaleFilter(int? width, int? height)
    {
        return (width, height) switch
        {
            (> 0, > 0) => $"scale={width}:{height}:force_original_aspect_ratio=decrease",
            (> 0, null) => $"scale={width}:-2",
            (null, > 0) => $"scale=-2:{height}",
            _ => string.Empty
        };
    }

    public static string BuildCenteredCropForAspectRatio(string aspectRatio)
    {
        return TryParseAspectRatio(aspectRatio, out var targetWidth, out var targetHeight)
            ? $"crop=w='if(gte(iw/ih,{targetWidth}/{targetHeight}),ih*{targetWidth}/{targetHeight},iw)':h='if(gte(iw/ih,{targetWidth}/{targetHeight}),ih,iw*{targetHeight}/{targetWidth})'"
            : string.Empty;
    }

    public static string BuildPadForAspectRatio(string aspectRatio)
    {
        return TryParseAspectRatio(aspectRatio, out var targetWidth, out var targetHeight)
            ? $"pad=w='if(gte(iw/ih,{targetWidth}/{targetHeight}),iw,ih*{targetWidth}/{targetHeight})':h='if(gte(iw/ih,{targetWidth}/{targetHeight}),iw*{targetHeight}/{targetWidth},ih)':x='(ow-iw)/2':y='(oh-ih)/2'"
            : string.Empty;
    }

    public static string GetPreferredQuality(string? quality)
    {
        return NormalizeKey(quality) switch
        {
            "high" => "high",
            "balanced" => "balanced",
            _ => "small"
        };
    }

    public static string BuildAspectRatio(MediaProfile? profile)
    {
        if (profile?.Width is not > 0 || profile.Height is not > 0)
        {
            return "unknown";
        }

        var gcd = GreatestCommonDivisor(profile.Width.Value, profile.Height.Value);
        return $"{profile.Width / gcd}:{profile.Height / gcd}";
    }

    public static string GetPresetDisplayName(string? preset)
    {
        var normalizedPreset = SocialPlatformAliasResolver.Normalize(preset) ?? NormalizeValue(preset);
        return string.IsNullOrWhiteSpace(normalizedPreset)
            ? "preset"
            : SocialPlatformAliasResolver.GetDisplayName(normalizedPreset);
    }

    private static int GreatestCommonDivisor(int left, int right)
    {
        while (right != 0)
        {
            (left, right) = (right, left % right);
        }

        return Math.Abs(left);
    }
}
