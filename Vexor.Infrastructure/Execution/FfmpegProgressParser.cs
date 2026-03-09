using System.Globalization;
using System.Text.RegularExpressions;
using Vexor.Models;

namespace Vexor.Execution;

internal static class FfmpegProgressParser
{
    private static readonly Regex TimeRegex = new(
        "time=(?<time>\\d{2}:\\d{2}:\\d{2}(?:\\.\\d{1,2})?)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static bool TryParse(
        string line,
        TimeSpan? expectedDuration,
        out CommandProgressUpdate update)
    {
        update = null!;

        var match = TimeRegex.Match(line);

        if (!match.Success ||
            !TimeSpan.TryParse(match.Groups["time"].Value, CultureInfo.InvariantCulture, out var processedDuration))
        {
            return false;
        }

        double? percentage = null;

        if (expectedDuration is { } duration && duration > TimeSpan.Zero)
        {
            percentage = Math.Clamp(processedDuration.TotalSeconds / duration.TotalSeconds * 100d, 0d, 100d);
        }

        update = new CommandProgressUpdate
        {
            Percentage = percentage,
            ProcessedDuration = processedDuration,
            StatusText = $"Processed {processedDuration:hh\\:mm\\:ss}"
        };

        return true;
    }
}
