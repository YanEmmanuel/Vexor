using System.Text.Json;
using System.Text.RegularExpressions;
using Vexor.Abstractions;
using Vexor.AI;
using Vexor.Domain.Intent;

namespace Vexor.IntentParsing;

public sealed class EmbeddedLlmIntentParser : IIntentParser
{
    private const string FileToken = "\"[^\"]+\\.[a-z0-9]{2,5}\"|'[^']+\\.[a-z0-9]{2,5}'|\\S+\\.[a-z0-9]{2,5}";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private static readonly Regex FileRegex = new(
        FileToken,
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex OutputFormatRegex = new(
        "\\b(?:to|into|para|em)\\s+(?<format>mp4|mov|mkv|webm|mp3|wav|aac|m4a|flac|gif|jpg|jpeg|png)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex VerticalCueRegex = new(
        "\\b(?:vertical|portrait|verticalize|verticalizar|vertcal|em\\s+p[ée]|formato\\s+vertical)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ShortFormCueRegex = new(
        "\\b(?:short[\\s-]?form(?:\\s+friendly)?|social[\\s-]?media\\s+friendly|vertical\\s+social|bom\\s+pra\\s+reels|bom\\s+para\\s+reels|bom\\s+pra\\s+tiktok|bom\\s+para\\s+tiktok|ideal\\s+para\\s+reels|ideal\\s+para\\s+tiktok)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly ModelManager _modelManager;
    private readonly IEmbeddedTextGenerator _textGenerator;

    public EmbeddedLlmIntentParser(
        ModelManager modelManager,
        IEmbeddedTextGenerator textGenerator)
    {
        _modelManager = modelManager;
        _textGenerator = textGenerator;
    }

    public async Task<IntentParseResult> ParseAsync(string instruction, CancellationToken cancellationToken = default)
    {
        string modelPath;

        try
        {
            modelPath = await _modelManager.EnsureModelAsync(cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return IntentParseResult.Failure([$"Embedded AI model is unavailable: {ex.Message}"]);
        }

        string rawResponse;

        try
        {
            rawResponse = await _textGenerator.GenerateAsync(modelPath, BuildPrompt(instruction), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return IntentParseResult.Failure([$"Embedded AI parser failed during inference: {ex.Message}"]);
        }

        if (string.IsNullOrWhiteSpace(rawResponse))
        {
            return IntentParseResult.Failure(["Embedded AI parser returned an empty response."]);
        }

        MediaIntent? intent;

        try
        {
            var json = ExtractJsonObject(rawResponse);
            intent = JsonSerializer.Deserialize<MediaIntent>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return IntentParseResult.Failure(["Embedded AI parser returned invalid JSON."]);
        }

        if (intent is null)
        {
            return IntentParseResult.Failure(["Embedded AI parser returned no intent object."]);
        }

        intent = SanitizeIntent(intent, instruction);

        if (intent.Goals.Count == 0)
        {
            return IntentParseResult.Failure(["Embedded AI parser returned an unsupported or empty goal list."]);
        }

        return IntentParseResult.Success(intent, 0.72d, nameof(EmbeddedLlmIntentParser));
    }

    private static string BuildPrompt(string instruction)
    {
        return """
               <|im_start|>system
               You are a semantic intent extraction engine for a CLI called Vexor.
               Convert the user request into exactly one JSON object.
               Never return markdown.
               Never explain your reasoning.
               Never output ffmpeg commands.
               Never output shell commands.
               Never invent filenames.
               User instructions may be written in English or Portuguese.
               Return partial intent when the user leaves details implicit.
               Never invent a social preset or platform.
               Only emit reframe_social when the user explicitly mentions a platform like TikTok/Reels/Shorts/Instagram or clearly asks for vertical 9:16 social output.
               If the platform is ambiguous, prefer partial intent instead of guessing.
               Informal leading-trim requests like "do começo até uns 20 segundos", "only the first 20 seconds", and "trim to about 20 seconds" should map to trim_time with start "00:00:00" (or "0"), end set to the requested target, and approximate="true" when the wording is approximate.
               Supported goal kinds:
               - convert_format
               - extract_audio
               - trim_time
               - crop_frame
               - resize
               - reframe_social
               - reduce_size
               - mute_audio
               - create_gif
               - generate_thumbnail
               - concat_clips
               - burn_subtitles
               - attach_subtitles
               - add_subtitles
               - apply_color_filter
               - advanced_ffmpeg
               Supported compatibility presets:
               - tiktok
               - instagram_reels
               - youtube_shorts
               - whatsapp
               - discord
               Use goals for desired transformations.
               Use constraints for output formats, compatibility targets, and aspect ratios.
               Use preferences for quality tradeoffs.
               Example:
               "cut this video from 00:10 to 00:25 and make it vertical for TikTok"
               ->
               {
                 "inputPath": null,
                 "inputPaths": [],
                 "goals": [
                   {"kind":"trim_time","parameters":{"start":"00:10","end":"00:25"}},
                   {"kind":"reframe_social","parameters":{"platform":"tiktok"}}
                 ],
                 "constraints": [
                   {"kind":"compatibility","value":"tiktok","parameters":{}}
                 ],
                 "preferences": [],
                 "output": {"path":null,"containerFormat":null,"videoCodec":null,"audioCodec":null,"preset":"tiktok"}
               }
               "deixa so os primeiros 20 segundos de video.mp4 e ideal pra TikTok"
               ->
               {
                 "inputPath": "video.mp4",
                 "inputPaths": [],
                 "goals": [
                   {"kind":"trim_time","parameters":{"start":"0","end":"20"}},
                   {"kind":"reframe_social","parameters":{"platform":"tiktok"}}
                 ],
                 "constraints": [
                   {"kind":"compatibility","value":"tiktok","parameters":{}}
                 ],
                 "preferences": [],
                 "output": {"path":null,"containerFormat":"mp4","videoCodec":null,"audioCodec":null,"preset":"tiktok"}
               }
               JSON schema:
               {
                 "inputPath": "string or null",
                 "inputPaths": ["string", "..."],
                 "goals": [{"kind":"string","parameters":{"key":"value or null"}}],
                 "constraints": [{"kind":"string","value":"string or null","parameters":{"key":"value or null"}}],
                 "preferences": [{"kind":"string","value":"string or null","parameters":{"key":"value or null"}}],
                 "output": {
                   "path": "string or null",
                   "containerFormat": "string or null",
                   "videoCodec": "string or null",
                   "audioCodec": "string or null",
                   "preset": "string or null"
                 }
               }
               <|im_end|>
               <|im_start|>user
               """ + Environment.NewLine + instruction + Environment.NewLine + """
               <|im_end|>
               <|im_start|>assistant
               """;
    }

    private static string ExtractJsonObject(string value)
    {
        var start = value.IndexOf('{');
        var end = value.LastIndexOf('}');

        if (start < 0 || end < start)
        {
            throw new JsonException("No JSON object found.");
        }

        return value[start..(end + 1)];
    }

    private static MediaIntent SanitizeIntent(MediaIntent intent, string instruction)
    {
        var heuristicIntent = BuildFallbackIntent(instruction);
        var resolvedSocialPreset = SocialPlatformAliasResolver.ResolvePreset(
            instruction,
            allowInstagramShortcut: HasReframeSignal(instruction));
        var normalizedOutputPreset = SocialPlatformAliasResolver.Normalize(intent.Output.Preset) ?? intent.Output.Preset;
        var extractedInputPaths = heuristicIntent.GetAllInputPaths();

        var goals = intent.Goals
            .Select(goal => SanitizeGoal(goal, resolvedSocialPreset, heuristicIntent))
            .Where(goal => goal is not null)
            .Cast<IntentGoal>()
            .ToArray();

        var constraints = intent.Constraints
            .Select(constraint => SanitizeConstraint(constraint, resolvedSocialPreset))
            .Where(constraint => constraint is not null)
            .Cast<IntentConstraint>()
            .ToArray();

        var sanitizedIntent = new MediaIntent
        {
            InputPath = extractedInputPaths.FirstOrDefault(),
            InputPaths = extractedInputPaths.Skip(1).ToArray(),
            Goals = goals,
            Constraints = constraints,
            Preferences = intent.Preferences
                .Where(preference => IntentPreferenceKinds.All.Contains(preference.Kind ?? string.Empty))
                .ToArray(),
            Output = new OutputTarget
            {
                Path = intent.Output.Path,
                ContainerFormat = intent.Output.ContainerFormat ?? heuristicIntent.Output.ContainerFormat,
                VideoCodec = intent.Output.VideoCodec,
                AudioCodec = intent.Output.AudioCodec,
                Preset = IsSocialPreset(normalizedOutputPreset) ? resolvedSocialPreset : normalizedOutputPreset ?? heuristicIntent.Output.Preset
            }
        };

        return MergeWithHeuristicRecovery(sanitizedIntent, heuristicIntent);
    }

    private static IntentGoal? SanitizeGoal(IntentGoal goal, string? resolvedSocialPreset, MediaIntent heuristicIntent)
    {
        if (!IntentGoalKinds.All.Contains(goal.Kind ?? string.Empty))
        {
            return null;
        }

        if (!string.Equals(goal.Kind, IntentGoalKinds.ReframeSocial, StringComparison.OrdinalIgnoreCase))
        {
            return goal;
        }

        var heuristicSocialGoal = heuristicIntent.Goals.FirstOrDefault(candidate =>
            string.Equals(candidate.Kind, IntentGoalKinds.ReframeSocial, StringComparison.OrdinalIgnoreCase));

        if (string.IsNullOrWhiteSpace(resolvedSocialPreset) && heuristicSocialGoal is null)
        {
            return null;
        }

        var parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        foreach (var pair in heuristicSocialGoal?.Parameters ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase))
        {
            parameters[pair.Key] = pair.Value;
        }

        foreach (var pair in goal.Parameters)
        {
            parameters[pair.Key] = pair.Value;
        }

        if (!string.IsNullOrWhiteSpace(resolvedSocialPreset))
        {
            parameters["platform"] = resolvedSocialPreset;
            parameters.Remove("platform_candidates");
        }
        else
        {
            parameters.Remove("platform");
        }

        return new IntentGoal
        {
            Kind = goal.Kind,
            Parameters = parameters
        };
    }

    private static IntentConstraint? SanitizeConstraint(IntentConstraint constraint, string? resolvedSocialPreset)
    {
        if (!string.Equals(constraint.Kind, IntentConstraintKinds.Compatibility, StringComparison.OrdinalIgnoreCase))
        {
            return constraint;
        }

        var normalizedValue = SocialPlatformAliasResolver.Normalize(constraint.Value) ?? constraint.Value;

        if (!IsSocialPreset(normalizedValue))
        {
            return new IntentConstraint
            {
                Kind = constraint.Kind,
                Value = normalizedValue,
                Parameters = new Dictionary<string, string?>(constraint.Parameters, StringComparer.OrdinalIgnoreCase)
            };
        }

        if (string.IsNullOrWhiteSpace(resolvedSocialPreset))
        {
            return null;
        }

        return new IntentConstraint
        {
            Kind = constraint.Kind,
            Value = resolvedSocialPreset,
            Parameters = new Dictionary<string, string?>(constraint.Parameters, StringComparer.OrdinalIgnoreCase)
        };
    }

    private static bool IsSocialPreset(string? preset)
    {
        return preset is SocialPresetNames.TikTok or SocialPresetNames.InstagramReels or SocialPresetNames.YoutubeShorts;
    }

    private static MediaIntent MergeWithHeuristicRecovery(MediaIntent sanitizedIntent, MediaIntent heuristicIntent)
    {
        var goals = MergeGoals(sanitizedIntent.Goals, heuristicIntent.Goals);
        var constraints = MergeConstraints(sanitizedIntent.Constraints, heuristicIntent.Constraints);
        var preferences = MergePreferences(sanitizedIntent.Preferences, heuristicIntent.Preferences);
        var allInputPaths = sanitizedIntent.GetAllInputPaths()
            .Concat(heuristicIntent.GetAllInputPaths())
            .Where(path => !string.IsNullOrWhiteSpace(path))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        return new MediaIntent
        {
            InputPath = allInputPaths.FirstOrDefault(),
            InputPaths = allInputPaths.Skip(1).ToArray(),
            Goals = goals,
            Constraints = constraints,
            Preferences = preferences,
            Output = new OutputTarget
            {
                Path = sanitizedIntent.Output.Path ?? heuristicIntent.Output.Path,
                ContainerFormat = sanitizedIntent.Output.ContainerFormat ?? heuristicIntent.Output.ContainerFormat,
                VideoCodec = sanitizedIntent.Output.VideoCodec,
                AudioCodec = sanitizedIntent.Output.AudioCodec,
                Preset = sanitizedIntent.Output.Preset ?? heuristicIntent.Output.Preset
            }
        };
    }

    private static IReadOnlyList<IntentGoal> MergeGoals(
        IReadOnlyList<IntentGoal> primary,
        IReadOnlyList<IntentGoal> fallback)
    {
        var merged = primary
            .Select(goal => new IntentGoal
            {
                Kind = goal.Kind,
                Parameters = new Dictionary<string, string?>(goal.Parameters, StringComparer.OrdinalIgnoreCase)
            })
            .ToList();

        foreach (var fallbackGoal in fallback)
        {
            var existingGoal = merged.FirstOrDefault(goal =>
                string.Equals(goal.Kind, fallbackGoal.Kind, StringComparison.OrdinalIgnoreCase));

            if (existingGoal is null)
            {
                merged.Add(new IntentGoal
                {
                    Kind = fallbackGoal.Kind,
                    Parameters = new Dictionary<string, string?>(fallbackGoal.Parameters, StringComparer.OrdinalIgnoreCase)
                });
                continue;
            }

            foreach (var pair in fallbackGoal.Parameters)
            {
                if (string.IsNullOrWhiteSpace(existingGoal.Get(pair.Key)))
                {
                    existingGoal.Parameters[pair.Key] = pair.Value;
                }
            }
        }

        return merged;
    }

    private static IReadOnlyList<IntentConstraint> MergeConstraints(
        IReadOnlyList<IntentConstraint> primary,
        IReadOnlyList<IntentConstraint> fallback)
    {
        var merged = primary
            .Select(constraint => new IntentConstraint
            {
                Kind = constraint.Kind,
                Value = constraint.Value,
                Parameters = new Dictionary<string, string?>(constraint.Parameters, StringComparer.OrdinalIgnoreCase)
            })
            .ToList();

        foreach (var fallbackConstraint in fallback)
        {
            if (merged.Any(constraint => string.Equals(constraint.Kind, fallbackConstraint.Kind, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            merged.Add(new IntentConstraint
            {
                Kind = fallbackConstraint.Kind,
                Value = fallbackConstraint.Value,
                Parameters = new Dictionary<string, string?>(fallbackConstraint.Parameters, StringComparer.OrdinalIgnoreCase)
            });
        }

        return merged;
    }

    private static IReadOnlyList<IntentPreference> MergePreferences(
        IReadOnlyList<IntentPreference> primary,
        IReadOnlyList<IntentPreference> fallback)
    {
        var merged = primary
            .Select(preference => new IntentPreference
            {
                Kind = preference.Kind,
                Value = preference.Value,
                Parameters = new Dictionary<string, string?>(preference.Parameters, StringComparer.OrdinalIgnoreCase)
            })
            .ToList();

        foreach (var fallbackPreference in fallback)
        {
            if (merged.Any(preference => string.Equals(preference.Kind, fallbackPreference.Kind, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            merged.Add(new IntentPreference
            {
                Kind = fallbackPreference.Kind,
                Value = fallbackPreference.Value,
                Parameters = new Dictionary<string, string?>(fallbackPreference.Parameters, StringComparer.OrdinalIgnoreCase)
            });
        }

        return merged;
    }

    private static MediaIntent BuildFallbackIntent(string instruction)
    {
        var inputPaths = ExtractMediaFiles(instruction);
        var goals = DetectFallbackGoals(instruction);
        var constraints = DetectFallbackConstraints(instruction);
        var preferences = DetectFallbackPreferences(instruction);
        var outputFormat = ExtractOutputFormat(instruction);
        var preset = DetectPreset(instruction);

        return new MediaIntent
        {
            InputPath = inputPaths.FirstOrDefault(),
            InputPaths = inputPaths.Skip(1).ToArray(),
            Goals = goals,
            Constraints = constraints,
            Preferences = preferences,
            Output = new OutputTarget
            {
                ContainerFormat = outputFormat,
                Preset = preset
            }
        };
    }

    private static IReadOnlyList<IntentGoal> DetectFallbackGoals(string instruction)
    {
        var goals = new List<IntentGoal>();
        var preset = DetectPreset(instruction);
        var mentionedPresets = DetectMentionedPresets(instruction);
        var hasVerticalCue = HasVerticalCue(instruction);
        var hasShortFormCue = HasShortFormCue(instruction);

        if (ShouldInferSocialReframeGoal(preset, mentionedPresets, hasVerticalCue, hasShortFormCue))
        {
            var parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(preset))
            {
                parameters["platform"] = preset;
            }
            else if (mentionedPresets.Count > 0)
            {
                parameters["platform_candidates"] = SocialPlatformAliasResolver.SerializeCandidates(mentionedPresets);
            }

            if (hasVerticalCue || hasShortFormCue)
            {
                parameters["orientation"] = "vertical";
            }

            goals.Add(new IntentGoal
            {
                Kind = IntentGoalKinds.ReframeSocial,
                Parameters = parameters
            });
        }

        if (goals.Count == 0 && hasVerticalCue)
        {
            goals.Add(new IntentGoal
            {
                Kind = IntentGoalKinds.CropFrame,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["aspect_ratio"] = "9:16"
                }
            });
        }

        return goals;
    }

    private static IReadOnlyList<IntentConstraint> DetectFallbackConstraints(string instruction)
    {
        var constraints = new List<IntentConstraint>();
        var outputFormat = ExtractOutputFormat(instruction);
        var preset = DetectPreset(instruction);

        if (!string.IsNullOrWhiteSpace(outputFormat))
        {
            constraints.Add(new IntentConstraint
            {
                Kind = IntentConstraintKinds.OutputFormat,
                Value = outputFormat
            });
        }

        if (!string.IsNullOrWhiteSpace(preset))
        {
            constraints.Add(new IntentConstraint
            {
                Kind = IntentConstraintKinds.Compatibility,
                Value = preset
            });
        }

        if (HasReframeSignal(instruction))
        {
            constraints.Add(new IntentConstraint
            {
                Kind = IntentConstraintKinds.AspectRatio,
                Value = "9:16"
            });
        }

        return constraints;
    }

    private static IReadOnlyList<IntentPreference> DetectFallbackPreferences(string instruction)
    {
        return SocialPlatformAliasResolver.AllowsFlexibleChoice(instruction)
            ? [
                new IntentPreference
                {
                    Kind = IntentPreferenceKinds.Flexibility,
                    Value = "high"
                }
            ]
            : Array.Empty<IntentPreference>();
    }

    private static IReadOnlyList<string> ExtractMediaFiles(string instruction)
    {
        return FileRegex.Matches(instruction)
            .Select(match => CleanToken(match.Value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    private static string? ExtractOutputFormat(string instruction)
    {
        var match = OutputFormatRegex.Match(instruction);
        return match.Success ? match.Groups["format"].Value.ToLowerInvariant() : null;
    }

    private static string? DetectPreset(string instruction)
    {
        return SocialPlatformAliasResolver.ResolvePreset(instruction, allowInstagramShortcut: HasInstagramShortcutContext(instruction));
    }

    private static IReadOnlyList<string> DetectMentionedPresets(string instruction)
    {
        return SocialPlatformAliasResolver.DetectMentionedPresets(instruction, allowInstagramShortcut: HasInstagramShortcutContext(instruction));
    }

    private static bool HasReframeSignal(string instruction)
    {
        return HasVerticalCue(instruction) || HasShortFormCue(instruction) || DetectMentionedPresets(instruction).Count > 0;
    }

    private static bool HasVerticalCue(string instruction)
    {
        return VerticalCueRegex.IsMatch(instruction);
    }

    private static bool HasShortFormCue(string instruction)
    {
        return ShortFormCueRegex.IsMatch(instruction);
    }

    private static bool HasInstagramShortcutContext(string instruction)
    {
        return HasVerticalCue(instruction) || HasShortFormCue(instruction);
    }

    private static bool ShouldInferSocialReframeGoal(
        string? preset,
        IReadOnlyList<string> mentionedPresets,
        bool hasVerticalCue,
        bool hasShortFormCue)
    {
        if (!string.IsNullOrWhiteSpace(preset))
        {
            return true;
        }

        if (mentionedPresets.Count > 1)
        {
            return true;
        }

        return hasShortFormCue || (hasVerticalCue && mentionedPresets.Count > 0);
    }

    private static string CleanToken(string value)
    {
        var trimmed = value.Trim();

        if ((trimmed.StartsWith('"') && trimmed.EndsWith('"')) ||
            (trimmed.StartsWith('\'') && trimmed.EndsWith('\'')))
        {
            trimmed = trimmed[1..^1];
        }

        return trimmed.TrimEnd('.', ',', ';', ':', '!', '?');
    }
}
