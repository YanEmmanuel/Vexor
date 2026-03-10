using System.Text.RegularExpressions;
using Vexor.Abstractions;
using Vexor.Domain.Intent;
using Vexor.Domain.Semantics;

namespace Vexor.Validation;

public sealed class MediaIntentValidator : IIntentValidator
{
    private enum ValidationPhase
    {
        SemanticViability,
        ExecutionReadiness
    }

    private static readonly Regex ResolutionRegex = new(
        @"^(?:\d{3,4}p|\d{2,5}x\d{2,5})$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AspectRatioRegex = new(
        @"^\d{1,2}:\d{1,2}$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly IReadOnlySet<string> QualityValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "small",
        "balanced",
        "high"
    };

    private static readonly IReadOnlySet<string> HighLowValues = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "low",
        "medium",
        "high"
    };

    private static readonly IReadOnlySet<string> CropStrategies = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "crop",
        "pad"
    };

    public ValidationResult<MediaIntent> ValidateSemanticViability(MediaIntent intent)
    {
        return ValidateCore(intent, ValidationPhase.SemanticViability);
    }

    public ValidationResult<MediaIntent> ValidateExecutionReadiness(MediaIntent intent)
    {
        return ValidateCore(intent, ValidationPhase.ExecutionReadiness);
    }

    public ValidationResult<MediaIntent> Validate(MediaIntent intent)
    {
        return ValidateExecutionReadiness(intent);
    }

    private static ValidationResult<MediaIntent> ValidateCore(MediaIntent intent, ValidationPhase phase)
    {
        var errors = new List<string>();
        var normalizedGoals = intent.Goals.Select(NormalizeGoal).ToArray();
        var normalizedConstraints = intent.Constraints.Select(NormalizeConstraint).ToArray();
        var normalizedPreferences = intent.Preferences.Select(NormalizePreference).ToArray();

        if (normalizedGoals.Length == 0)
        {
            errors.Add("At least one intent goal is required.");
        }

        if (phase == ValidationPhase.ExecutionReadiness &&
            string.IsNullOrWhiteSpace(intent.InputPath) &&
            intent.InputPaths.Count == 0)
        {
            errors.Add("A primary input media path is required.");
        }

        foreach (var goal in normalizedGoals)
        {
            if (!IntentGoalKinds.All.Contains(goal.Kind ?? string.Empty))
            {
                errors.Add($"Unsupported goal '{goal.Kind}'.");
                continue;
            }

            switch (goal.Kind)
            {
                case IntentGoalKinds.TrimTime:
                    if (phase == ValidationPhase.ExecutionReadiness)
                    {
                        Require(goal.Get("start"), "trim_time requires a start timestamp.", errors);
                        Require(goal.Get("end"), "trim_time requires an end timestamp.", errors);
                    }

                    break;
                case IntentGoalKinds.CropFrame:
                    if (string.IsNullOrWhiteSpace(goal.Get("aspect_ratio")) &&
                        (string.IsNullOrWhiteSpace(goal.Get("width")) || string.IsNullOrWhiteSpace(goal.Get("height"))))
                    {
                        errors.Add("crop_frame requires an aspect_ratio or explicit width/height.");
                    }

                    if (!string.IsNullOrWhiteSpace(goal.Get("aspect_ratio")) &&
                        !AspectRatioRegex.IsMatch(goal.Get("aspect_ratio")!))
                    {
                        errors.Add("crop_frame aspect_ratio must use values like 9:16.");
                    }

                    if (!string.IsNullOrWhiteSpace(goal.Get("strategy")) &&
                        !CropStrategies.Contains(goal.Get("strategy")!))
                    {
                        errors.Add("crop_frame strategy must be crop or pad.");
                    }

                    break;
                case IntentGoalKinds.Resize:
                    if (!ResolutionRegex.IsMatch(goal.Get("resolution") ?? string.Empty))
                    {
                        errors.Add("resize requires a resolution like 720p or 1280x720.");
                    }

                    break;
                case IntentGoalKinds.ReframeSocial:
                    var normalizedPlatform = SocialPlatformAliasResolver.Normalize(goal.Get("platform")) ?? goal.Get("platform");

                    if (!string.IsNullOrWhiteSpace(normalizedPlatform))
                    {
                        if (!SocialPresetNames.All.Contains(normalizedPlatform))
                        {
                            errors.Add("reframe_social requires a supported platform preset.");
                        }
                    }
                    else if (phase == ValidationPhase.ExecutionReadiness)
                    {
                        errors.Add("reframe_social requires a supported platform preset.");
                    }
                    else if (!HasPartialSocialSignal(goal, normalizedConstraints, intent.Output.Preset))
                    {
                        errors.Add("reframe_social requires either a supported platform or partial social-video cues.");
                    }

                    break;
                case IntentGoalKinds.ConcatClips:
                    if (phase == ValidationPhase.ExecutionReadiness &&
                        intent.GetAllInputPaths().Count < 2)
                    {
                        errors.Add("concat_clips requires at least two input files.");
                    }

                    break;
                case IntentGoalKinds.BurnSubtitles:
                case IntentGoalKinds.AttachSubtitles:
                case IntentGoalKinds.AddSubtitles:
                    if (phase == ValidationPhase.ExecutionReadiness)
                    {
                        var goalName = goal.Kind;
                        Require(goal.Get("subtitle_file"), $"{goalName} requires a subtitle_file.", errors);
                    }

                    if (string.Equals(goal.Kind, IntentGoalKinds.AddSubtitles, StringComparison.OrdinalIgnoreCase) &&
                        !string.IsNullOrWhiteSpace(goal.Get("mode")) &&
                        string.IsNullOrWhiteSpace(SemanticMediaCatalog.NormalizeSubtitleMode(goal.Get("mode"))))
                    {
                        errors.Add("add_subtitles mode must be burn or attach.");
                    }

                    break;
                case IntentGoalKinds.ApplyColorFilter:
                    if (!string.IsNullOrWhiteSpace(goal.Get("style")) &&
                        string.IsNullOrWhiteSpace(SemanticMediaCatalog.NormalizeColorStyle(goal.Get("style"))))
                    {
                        errors.Add("apply_color_filter style is unsupported.");
                    }

                    break;
                case IntentGoalKinds.AdvancedFfmpeg:
                    if (string.IsNullOrWhiteSpace(goal.Get("ffmpeg_args")) &&
                        string.IsNullOrWhiteSpace(goal.Get("global_options")) &&
                        string.IsNullOrWhiteSpace(goal.Get("video_filter")) &&
                        string.IsNullOrWhiteSpace(goal.Get("audio_filter")) &&
                        string.IsNullOrWhiteSpace(goal.Get("filter_complex")))
                    {
                        errors.Add("advanced_ffmpeg requires at least one explicit FFmpeg option or filter.");
                    }

                    break;
            }
        }

        foreach (var constraint in normalizedConstraints)
        {
            if (!IntentConstraintKinds.All.Contains(constraint.Kind ?? string.Empty))
            {
                errors.Add($"Unsupported constraint '{constraint.Kind}'.");
                continue;
            }

            if (string.Equals(constraint.Kind, IntentConstraintKinds.AspectRatio, StringComparison.OrdinalIgnoreCase) &&
                !AspectRatioRegex.IsMatch(constraint.Value ?? string.Empty))
            {
                errors.Add("aspect_ratio constraints must use values like 9:16.");
            }

            if (string.Equals(constraint.Kind, IntentConstraintKinds.Compatibility, StringComparison.OrdinalIgnoreCase) &&
                !SocialPresetNames.All.Contains(constraint.Value ?? string.Empty))
            {
                errors.Add($"Unsupported compatibility preset '{constraint.Value}'.");
            }
        }

        foreach (var preference in normalizedPreferences)
        {
            if (!IntentPreferenceKinds.All.Contains(preference.Kind ?? string.Empty))
            {
                errors.Add($"Unsupported preference '{preference.Kind}'.");
                continue;
            }

            if (string.Equals(preference.Kind, IntentPreferenceKinds.Quality, StringComparison.OrdinalIgnoreCase) &&
                !QualityValues.Contains(preference.Value ?? string.Empty))
            {
                errors.Add($"Unsupported quality preference '{preference.Value}'.");
            }

            if ((string.Equals(preference.Kind, IntentPreferenceKinds.CropSafety, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(preference.Kind, IntentPreferenceKinds.Flexibility, StringComparison.OrdinalIgnoreCase)) &&
                !HighLowValues.Contains(preference.Value ?? string.Empty))
            {
                errors.Add($"Unsupported {preference.Kind} preference '{preference.Value}'.");
            }
        }

        return errors.Count > 0
            ? ValidationResult<MediaIntent>.Failure(errors)
            : ValidationResult<MediaIntent>.Success(new MediaIntent
            {
                InputPath = NormalizeValue(intent.InputPath),
                InputPaths = intent.InputPaths.Select(NormalizeValue).Where(path => !string.IsNullOrWhiteSpace(path)).Cast<string>().ToArray(),
                Goals = normalizedGoals,
                Constraints = normalizedConstraints,
                Preferences = normalizedPreferences,
                Output = new OutputTarget
                {
                    Path = NormalizeValue(intent.Output.Path),
                    ContainerFormat = NormalizeKey(intent.Output.ContainerFormat),
                    VideoCodec = NormalizeKey(intent.Output.VideoCodec),
                    AudioCodec = NormalizeKey(intent.Output.AudioCodec),
                    Preset = SocialPlatformAliasResolver.Normalize(intent.Output.Preset) ?? NormalizeKey(intent.Output.Preset)
                }
            });
    }

    private static bool HasPartialSocialSignal(
        IntentGoal goal,
        IReadOnlyList<IntentConstraint> constraints,
        string? outputPreset)
    {
        var platformCandidates = SocialPlatformAliasResolver.ParseCandidates(goal.Get("platform_candidates"));

        if (platformCandidates.Count > 0)
        {
            return true;
        }

        if (string.Equals(goal.Get("orientation"), "vertical", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (string.Equals(NormalizeKey(outputPreset), SocialPresetNames.TikTok, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(NormalizeKey(outputPreset), SocialPresetNames.InstagramReels, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(NormalizeKey(outputPreset), SocialPresetNames.YoutubeShorts, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return constraints.Any(constraint =>
            string.Equals(constraint.Kind, IntentConstraintKinds.AspectRatio, StringComparison.OrdinalIgnoreCase) &&
            string.Equals(constraint.Value, "9:16", StringComparison.OrdinalIgnoreCase));
    }

    private static IntentGoal NormalizeGoal(IntentGoal goal)
    {
        return new IntentGoal
        {
            Kind = NormalizeKey(goal.Kind),
            Parameters = NormalizeGoalParameters(goal).ToDictionary(
                pair => NormalizeKey(pair.Key) ?? string.Empty,
                pair => NormalizeValue(pair.Value),
                StringComparer.OrdinalIgnoreCase)
        };
    }

    private static IntentConstraint NormalizeConstraint(IntentConstraint constraint)
    {
        var normalizedValue = NormalizeKey(constraint.Value);

        if (string.Equals(NormalizeKey(constraint.Kind), IntentConstraintKinds.Compatibility, StringComparison.OrdinalIgnoreCase))
        {
            normalizedValue = SocialPlatformAliasResolver.Normalize(normalizedValue) ?? normalizedValue;
        }

        return new IntentConstraint
        {
            Kind = NormalizeKey(constraint.Kind),
            Value = normalizedValue,
            Parameters = constraint.Parameters.ToDictionary(
                pair => NormalizeKey(pair.Key) ?? string.Empty,
                pair => NormalizeValue(pair.Value),
                StringComparer.OrdinalIgnoreCase)
        };
    }

    private static IntentPreference NormalizePreference(IntentPreference preference)
    {
        return new IntentPreference
        {
            Kind = NormalizeKey(preference.Kind),
            Value = NormalizeKey(preference.Value),
            Parameters = preference.Parameters.ToDictionary(
                pair => NormalizeKey(pair.Key) ?? string.Empty,
                pair => NormalizeValue(pair.Value),
                StringComparer.OrdinalIgnoreCase)
        };
    }

    private static void Require(string? value, string message, ICollection<string> errors)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors.Add(message);
        }
    }

    private static string? NormalizeKey(string? value)
    {
        var normalized = NormalizeValue(value);
        return normalized?.ToLowerInvariant();
    }

    private static IEnumerable<KeyValuePair<string, string?>> NormalizeGoalParameters(IntentGoal goal)
    {
        foreach (var pair in goal.Parameters)
        {
            var key = NormalizeKey(pair.Key) ?? string.Empty;
            var value = NormalizeValue(pair.Value);

            if (string.Equals(NormalizeKey(goal.Kind), IntentGoalKinds.ReframeSocial, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(key, "platform", StringComparison.OrdinalIgnoreCase))
            {
                value = SocialPlatformAliasResolver.Normalize(value) ?? value;
            }

            yield return new KeyValuePair<string, string?>(key, value);
        }
    }

    private static string? NormalizeValue(string? value)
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

        return trimmed;
    }
}
