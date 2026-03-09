using System.Globalization;
using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.Validation;

namespace Vexor.Planning;

internal static class ApproximateTrimConstraintResolver
{
    private static readonly TimeSpan DefaultApproximateTolerance = TimeSpan.FromSeconds(0.5d);

    public static ResolvedTrimConstraint Resolve(IntentGoal goal, MediaProfile? mediaProfile)
    {
        var start = goal.Get("start");
        var end = goal.Get("end");
        var isApproximate = IsApproximate(goal);
        var tolerance = GetTolerance(goal);

        if (!TimestampUtility.TryNormalize(start, out var normalizedStart, out var startTime) ||
            !TimestampUtility.TryNormalize(end, out var normalizedEnd, out var endTime))
        {
            return new ResolvedTrimConstraint(
                start,
                end,
                false,
                isApproximate,
                tolerance,
                null);
        }

        if (!isApproximate ||
            mediaProfile?.Duration is not TimeSpan inputDuration ||
            startTime != TimeSpan.Zero)
        {
            return new ResolvedTrimConstraint(
                normalizedStart,
                normalizedEnd,
                false,
                isApproximate,
                tolerance,
                null);
        }

        var requestedDuration = endTime - startTime;

        if (requestedDuration <= TimeSpan.Zero)
        {
            return new ResolvedTrimConstraint(
                normalizedStart,
                normalizedEnd,
                false,
                isApproximate,
                tolerance,
                null);
        }

        if (Math.Abs((inputDuration - requestedDuration).TotalSeconds) <= tolerance.TotalSeconds)
        {
            return new ResolvedTrimConstraint(
                normalizedStart,
                normalizedEnd,
                true,
                isApproximate,
                tolerance,
                $"Input duration already matches the requested approximate {DescribeDuration(requestedDuration)} target.");
        }

        return new ResolvedTrimConstraint(
            normalizedStart,
            normalizedEnd,
            false,
            isApproximate,
            tolerance,
            null);
    }

    private static bool IsApproximate(IntentGoal goal)
    {
        var value = goal.Get("approximate");
        return value is not null &&
               (string.Equals(value, "true", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "yes", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "approximate", StringComparison.OrdinalIgnoreCase));
    }

    private static TimeSpan GetTolerance(IntentGoal goal)
    {
        var rawValue = goal.Get("tolerance_seconds");

        return double.TryParse(rawValue, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) &&
               seconds >= 0d
            ? TimeSpan.FromSeconds(seconds)
            : DefaultApproximateTolerance;
    }

    private static string DescribeDuration(TimeSpan value)
    {
        var totalSeconds = value.TotalSeconds;
        var formatted = Math.Abs(totalSeconds % 1d) < 0.001d
            ? ((int)totalSeconds).ToString(CultureInfo.InvariantCulture)
            : totalSeconds.ToString("0.###", CultureInfo.InvariantCulture);

        return $"{formatted}-second";
    }
}

internal sealed record ResolvedTrimConstraint(
    string? Start,
    string? End,
    bool SkipTrim,
    bool IsApproximate,
    TimeSpan Tolerance,
    string? Note);
