using Vexor.Abstractions;
using Vexor.Domain.Intent;
using Vexor.Domain.Semantics;
using Vexor.IntentParsing;

namespace Vexor.IntentResolution;

public sealed class IntentEnricher : IIntentEnricher
{
    private const double ConfidentDefaultThreshold = 0.60d;

    public MediaIntent Enrich(MediaIntent intent, string instruction, double confidence)
    {
        var inputPaths = intent.GetAllInputPaths();
        var goals = intent.Goals.Select(CloneGoal).ToList();
        var constraints = intent.Constraints.Select(CloneConstraint).ToList();
        var preferences = intent.Preferences.Select(ClonePreference).ToList();
        var outputFormat = intent.Output.ContainerFormat ?? GetConstraintValue(constraints, IntentConstraintKinds.OutputFormat);
        var preset = intent.Output.Preset ?? GetConstraintValue(constraints, IntentConstraintKinds.Compatibility) ?? SemanticIntentHeuristics.DetectPreset(instruction);

        if (!string.IsNullOrWhiteSpace(preset) &&
            constraints.All(constraint => !string.Equals(constraint.Kind, IntentConstraintKinds.Compatibility, StringComparison.OrdinalIgnoreCase)))
        {
            constraints.Add(new IntentConstraint
            {
                Kind = IntentConstraintKinds.Compatibility,
                Value = preset
            });
        }

        if (!string.IsNullOrWhiteSpace(preset) &&
            goals.All(goal => !string.Equals(goal.Kind, IntentGoalKinds.ReframeSocial, StringComparison.OrdinalIgnoreCase)) &&
            preset is SocialPresetNames.TikTok or SocialPresetNames.InstagramReels or SocialPresetNames.YoutubeShorts)
        {
            goals.Add(new IntentGoal
            {
                Kind = IntentGoalKinds.ReframeSocial,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["platform"] = preset
                }
            });
        }

        foreach (var goal in goals.Where(goal =>
                     string.Equals(goal.Kind, IntentGoalKinds.ReframeSocial, StringComparison.OrdinalIgnoreCase) &&
                     string.IsNullOrWhiteSpace(goal.Get("platform")) &&
                     !string.IsNullOrWhiteSpace(preset)))
        {
            goal.Parameters["platform"] = preset;
            goal.Parameters.Remove("platform_candidates");
        }

        if (!string.IsNullOrWhiteSpace(preset) &&
            goals.All(goal => !string.Equals(goal.Kind, IntentGoalKinds.ReduceSize, StringComparison.OrdinalIgnoreCase)) &&
            preset is SocialPresetNames.Whatsapp or SocialPresetNames.Discord)
        {
            goals.Add(new IntentGoal
            {
                Kind = IntentGoalKinds.ReduceSize
            });
        }

        if (goals.All(goal => !string.Equals(goal.Kind, IntentGoalKinds.TrimTime, StringComparison.OrdinalIgnoreCase)) &&
            SemanticIntentHeuristics.TryExtractImplicitTrimGoal(instruction, out var implicitTrimGoal) &&
            implicitTrimGoal is not null)
        {
            goals.Insert(0, implicitTrimGoal);
        }

        if (goals.Any(goal => string.Equals(goal.Kind, IntentGoalKinds.ExtractAudio, StringComparison.OrdinalIgnoreCase)) &&
            string.IsNullOrWhiteSpace(outputFormat) &&
            confidence >= ConfidentDefaultThreshold)
        {
            outputFormat = "mp3";
        }

        if (goals.Any(goal => string.Equals(goal.Kind, IntentGoalKinds.CreateGif, StringComparison.OrdinalIgnoreCase)))
        {
            outputFormat = "gif";
        }

        if (goals.Any(goal => string.Equals(goal.Kind, IntentGoalKinds.GenerateThumbnail, StringComparison.OrdinalIgnoreCase)))
        {
            outputFormat ??= "jpg";
        }

        if (goals.Any(goal => string.Equals(goal.Kind, IntentGoalKinds.ReduceSize, StringComparison.OrdinalIgnoreCase)) &&
            preferences.All(preference => !string.Equals(preference.Kind, IntentPreferenceKinds.Quality, StringComparison.OrdinalIgnoreCase)))
        {
            preferences.Add(new IntentPreference
            {
                Kind = IntentPreferenceKinds.Quality,
                Value = "small"
            });
        }

        if (!string.IsNullOrWhiteSpace(outputFormat) &&
            goals.All(goal => !string.Equals(goal.Kind, IntentGoalKinds.ConvertFormat, StringComparison.OrdinalIgnoreCase)) &&
            goals.Any(goal => string.Equals(goal.Kind, IntentGoalKinds.ExtractAudio, StringComparison.OrdinalIgnoreCase)))
        {
            goals.Add(new IntentGoal
            {
                Kind = IntentGoalKinds.ConvertFormat,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["format"] = outputFormat
                }
            });
        }

        foreach (var goal in goals)
        {
            if (string.Equals(goal.Kind, IntentGoalKinds.AddSubtitles, StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(goal.Get("mode")))
            {
                goal.Parameters["mode"] = SemanticMediaCatalog.SubtitleModeBurn;
            }

            if (string.Equals(goal.Kind, IntentGoalKinds.ConvertFormat, StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(goal.Get("format")))
            {
                goal.Parameters["format"] = outputFormat;
            }

            if (string.Equals(goal.Kind, IntentGoalKinds.CropFrame, StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(goal.Get("aspect_ratio")))
            {
                goal.Parameters["aspect_ratio"] = GetConstraintValue(constraints, IntentConstraintKinds.AspectRatio);
            }
        }

        return new MediaIntent
        {
            InputPath = inputPaths.FirstOrDefault(),
            InputPaths = inputPaths.Skip(1).ToArray(),
            Goals = goals.ToArray(),
            Constraints = constraints.ToArray(),
            Preferences = preferences.ToArray(),
            Output = new OutputTarget
            {
                Path = intent.Output.Path,
                ContainerFormat = outputFormat ?? intent.Output.ContainerFormat ?? (preset is not null ? "mp4" : null),
                VideoCodec = intent.Output.VideoCodec,
                AudioCodec = intent.Output.AudioCodec,
                Preset = preset
            }
        };
    }

    private static IntentGoal CloneGoal(IntentGoal goal)
    {
        return new IntentGoal
        {
            Kind = goal.Kind,
            Parameters = new Dictionary<string, string?>(goal.Parameters, StringComparer.OrdinalIgnoreCase)
        };
    }

    private static IntentConstraint CloneConstraint(IntentConstraint constraint)
    {
        return new IntentConstraint
        {
            Kind = constraint.Kind,
            Value = constraint.Value,
            Parameters = new Dictionary<string, string?>(constraint.Parameters, StringComparer.OrdinalIgnoreCase)
        };
    }

    private static IntentPreference ClonePreference(IntentPreference preference)
    {
        return new IntentPreference
        {
            Kind = preference.Kind,
            Value = preference.Value,
            Parameters = new Dictionary<string, string?>(preference.Parameters, StringComparer.OrdinalIgnoreCase)
        };
    }

    private static string? GetConstraintValue(IEnumerable<IntentConstraint> constraints, string kind)
    {
        return constraints.FirstOrDefault(constraint =>
            string.Equals(constraint.Kind, kind, StringComparison.OrdinalIgnoreCase))?.Value;
    }
}
