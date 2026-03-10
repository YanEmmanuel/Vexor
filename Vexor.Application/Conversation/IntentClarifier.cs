using System.Text.RegularExpressions;
using Vexor.Abstractions;
using Vexor.Domain.Conversation;
using Vexor.Domain.Intent;
using Vexor.Domain.Semantics;
using Vexor.IntentParsing;
using Vexor.Validation;

namespace Vexor.Conversation;

public sealed class IntentClarifier : IIntentClarifier
{
    private static readonly Regex TimestampRegex = new(
        "\\b\\d{1,2}:\\d{2}(?::\\d{2})?\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private readonly IClarificationQuestionGenerator _questionGenerator;

    public IntentClarifier(IClarificationQuestionGenerator questionGenerator)
    {
        _questionGenerator = questionGenerator;
    }

    public ConversationState Start(MediaIntent intent, string instruction)
    {
        var normalizedIntent = NormalizeCandidateInputs(intent);

        return new ConversationState
        {
            OriginalInstruction = instruction,
            CurrentIntent = normalizedIntent,
            Language = ConversationLanguageDetector.Detect(instruction),
            MissingFields = DetectMissingFields(normalizedIntent, instruction)
        };
    }

    public async Task<ClarificationPrompt?> GetNextPromptAsync(
        ConversationState state,
        CancellationToken cancellationToken = default)
    {
        var nextField = state.MissingFields.FirstOrDefault();

        if (nextField is null)
        {
            return null;
        }

        var question = await _questionGenerator.GenerateQuestionAsync(state, nextField, cancellationToken);

        return new ClarificationPrompt
        {
            Field = nextField,
            Question = question,
            Options = nextField.Options
        };
    }

    public ValidationResult<ConversationState> ApplyAnswer(
        ConversationState state,
        ClarificationPrompt prompt,
        string answer)
    {
        var normalizedAnswer = answer.Trim();

        if (string.IsNullOrWhiteSpace(normalizedAnswer))
        {
            return ValidationResult<ConversationState>.Failure(BuildError(state.Language, prompt.Field.FieldId));
        }

        MediaIntent? updatedIntent;
        string? error;

        switch (prompt.Field.FieldId)
        {
            case ConversationFieldIds.InputPath:
                updatedIntent = ApplyInputPath(state.CurrentIntent, normalizedAnswer, out error);
                break;
            case ConversationFieldIds.SelectedInputPath:
                updatedIntent = ApplySelectedInputPath(state.CurrentIntent, prompt.Field, normalizedAnswer, out error);
                break;
            case ConversationFieldIds.TrimRange:
                updatedIntent = ApplyTrimRange(state.CurrentIntent, normalizedAnswer, out error);
                break;
            case ConversationFieldIds.PlatformPreset:
                updatedIntent = ApplyPlatformPreset(state.CurrentIntent, prompt.Field, normalizedAnswer, out error);
                break;
            case ConversationFieldIds.CropStrategy:
                updatedIntent = ApplyCropStrategy(state.CurrentIntent, prompt.Field, normalizedAnswer, out error);
                break;
            case ConversationFieldIds.SubtitleMode:
                updatedIntent = ApplySubtitleMode(state.CurrentIntent, normalizedAnswer, out error);
                break;
            case ConversationFieldIds.ColorFilterStyle:
                updatedIntent = ApplyColorFilterStyle(state.CurrentIntent, normalizedAnswer, out error);
                break;
            default:
                updatedIntent = null;
                error = BuildError(state.Language, prompt.Field.FieldId);
                break;
        }

        if (updatedIntent is null)
        {
            return ValidationResult<ConversationState>.Failure(error ?? BuildError(state.Language, prompt.Field.FieldId));
        }

        return ValidationResult<ConversationState>.Success(new ConversationState
        {
            OriginalInstruction = state.OriginalInstruction,
            CurrentIntent = updatedIntent,
            Language = state.Language,
            MissingFields = DetectMissingFields(updatedIntent, state.OriginalInstruction),
            LastQuestion = prompt.Question,
            PreviousAnswers =
            [
                .. state.PreviousAnswers,
                new ConversationAnswer
                {
                    FieldId = prompt.Field.FieldId,
                    Question = prompt.Question,
                    Response = normalizedAnswer,
                    WasAccepted = true
                }
            ]
        });
    }

    private static IReadOnlyList<MissingIntentField> DetectMissingFields(MediaIntent intent, string instruction)
    {
        var missingFields = new List<MissingIntentField>();
        var inputs = intent.GetAllInputPaths();
        var hasConcatGoal = HasGoal(intent, IntentGoalKinds.ConcatClips);
        var trimGoal = intent.Goals.FirstOrDefault(goal =>
            string.Equals(goal.Kind, IntentGoalKinds.TrimTime, StringComparison.OrdinalIgnoreCase));

        if (inputs.Count > 1 && !hasConcatGoal)
        {
            missingFields.Add(new MissingIntentField
            {
                FieldId = ConversationFieldIds.SelectedInputPath,
                GoalKind = GuessPrimaryGoal(intent),
                Reason = "multiple_inputs_detected",
                Description = "Multiple input files were detected for a single-input task.",
                Options = inputs.ToArray()
            });

            return missingFields;
        }

        if (string.IsNullOrWhiteSpace(intent.InputPath) &&
            (intent.Goals.Count > 0 || intent.Constraints.Count > 0 || intent.Preferences.Count > 0))
        {
            missingFields.Add(new MissingIntentField
            {
                FieldId = ConversationFieldIds.InputPath,
                GoalKind = GuessPrimaryGoal(intent),
                Reason = "missing_input_path",
                Description = "The primary input media file is missing."
            });
        }

        if (trimGoal is not null &&
            (string.IsNullOrWhiteSpace(trimGoal.Get("start")) || string.IsNullOrWhiteSpace(trimGoal.Get("end"))))
        {
            missingFields.Add(new MissingIntentField
            {
                FieldId = ConversationFieldIds.TrimRange,
                GoalKind = IntentGoalKinds.TrimTime,
                Reason = "missing_trim_range",
                Description = "The trim goal is missing its time range."
            });
        }

        var colorGoal = intent.Goals.FirstOrDefault(goal =>
            string.Equals(goal.Kind, IntentGoalKinds.ApplyColorFilter, StringComparison.OrdinalIgnoreCase));

        if (colorGoal is not null &&
            string.IsNullOrWhiteSpace(SemanticMediaCatalog.NormalizeColorStyle(colorGoal.Get("style"))))
        {
            missingFields.Add(new MissingIntentField
            {
                FieldId = ConversationFieldIds.ColorFilterStyle,
                GoalKind = IntentGoalKinds.ApplyColorFilter,
                Reason = "missing_color_filter_style",
                Description = "A generic color-filter request needs a concrete look.",
                Options = SemanticMediaCatalog.ColorFilterOptions
                    .Select(SemanticMediaCatalog.GetColorFilterDisplayName)
                    .ToArray()
            });
        }

        if (ShouldClarifyPlatform(intent, instruction, out var platformOptions))
        {
            missingFields.Add(new MissingIntentField
            {
                FieldId = ConversationFieldIds.PlatformPreset,
                GoalKind = IntentGoalKinds.ReframeSocial,
                Reason = "ambiguous_platform_preset",
                Description = "Multiple social platform presets were mentioned.",
                Options = platformOptions
                    .Select(SocialPlatformAliasResolver.GetDisplayName)
                    .ToArray()
            });
        }

        if (!missingFields.Any(field => field.FieldId == ConversationFieldIds.PlatformPreset) &&
            NeedsCropStrategy(intent))
        {
            missingFields.Add(new MissingIntentField
            {
                FieldId = ConversationFieldIds.CropStrategy,
                GoalKind = IntentGoalKinds.CropFrame,
                Reason = "ambiguous_crop_strategy",
                Description = "The requested aspect-ratio change needs a crop-or-pad decision.",
                Options = ["crop", "pad"],
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["aspect_ratio"] = GetAspectRatio(intent)
                }
            });
        }

        return missingFields;
    }

    private static MediaIntent? ApplyInputPath(MediaIntent intent, string answer, out string? error)
    {
        var candidatePaths = DeduplicatePaths(SemanticIntentHeuristics.ExtractMediaFiles(answer));
        var resolvedPath = candidatePaths.Count switch
        {
            1 => candidatePaths[0],
            0 => TryInterpretAnswerAsPath(answer),
            _ => null
        };

        if (string.IsNullOrWhiteSpace(resolvedPath))
        {
            error = "Unable to determine a single input file from the answer.";
            return null;
        }

        error = null;
        return new MediaIntent
        {
            InputPath = resolvedPath,
            InputPaths = Array.Empty<string>(),
            Goals = intent.Goals,
            Constraints = intent.Constraints,
            Preferences = intent.Preferences,
            Output = intent.Output
        };
    }

    private static MediaIntent? ApplyPlatformPreset(
        MediaIntent intent,
        MissingIntentField field,
        string answer,
        out string? error)
    {
        if (!TryResolvePlatformSelection(field.Options, answer, out var selectedPreset))
        {
            error = "Unable to determine which platform preset was selected.";
            return null;
        }

        var goals = intent.Goals.ToList();
        var existingGoalIndex = goals.FindIndex(goal =>
            string.Equals(goal.Kind, IntentGoalKinds.ReframeSocial, StringComparison.OrdinalIgnoreCase));

        var platformGoal = new IntentGoal
        {
            Kind = IntentGoalKinds.ReframeSocial,
            Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["platform"] = selectedPreset
            }
        };

        if (existingGoalIndex >= 0)
        {
            goals[existingGoalIndex] = platformGoal;
        }
        else
        {
            goals.Add(platformGoal);
        }

        var constraints = intent.Constraints
            .Where(constraint => !string.Equals(constraint.Kind, IntentConstraintKinds.Compatibility, StringComparison.OrdinalIgnoreCase))
            .ToList();
        constraints.Add(new IntentConstraint
        {
            Kind = IntentConstraintKinds.Compatibility,
            Value = selectedPreset
        });

        error = null;
        return new MediaIntent
        {
            InputPath = intent.InputPath,
            InputPaths = intent.InputPaths,
            Goals = goals.ToArray(),
            Constraints = constraints.ToArray(),
            Preferences = intent.Preferences,
            Output = new OutputTarget
            {
                Path = intent.Output.Path,
                ContainerFormat = intent.Output.ContainerFormat,
                VideoCodec = intent.Output.VideoCodec,
                AudioCodec = intent.Output.AudioCodec,
                Preset = selectedPreset
            }
        };
    }

    private static MediaIntent? ApplySelectedInputPath(
        MediaIntent intent,
        MissingIntentField field,
        string answer,
        out string? error)
    {
        if (!TryResolveSelection(field.Options, answer, out var selectedPath))
        {
            error = "Unable to match the answer to one of the detected input files.";
            return null;
        }

        error = null;
        return new MediaIntent
        {
            InputPath = selectedPath,
            InputPaths = Array.Empty<string>(),
            Goals = intent.Goals,
            Constraints = intent.Constraints,
            Preferences = intent.Preferences,
            Output = intent.Output
        };
    }

    private static MediaIntent? ApplyTrimRange(MediaIntent intent, string answer, out string? error)
    {
        IntentGoal? extractedTrimGoal = null;

        if (!TryExtractTimeRange(answer, out var start, out var end) &&
            !(SemanticIntentHeuristics.TryExtractImplicitTrimGoal(answer, out extractedTrimGoal) &&
              extractedTrimGoal is not null))
        {
            error = "Unable to determine the trim time range from the answer.";
            return null;
        }

        var updatedGoals = intent.Goals
            .Select(goal =>
            {
                if (!string.Equals(goal.Kind, IntentGoalKinds.TrimTime, StringComparison.OrdinalIgnoreCase))
                {
                    return goal;
                }

                var parameters = extractedTrimGoal is null
                    ? new Dictionary<string, string?>(goal.Parameters, StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, string?>(extractedTrimGoal.Parameters, StringComparer.OrdinalIgnoreCase);

                if (!string.IsNullOrWhiteSpace(start))
                {
                    parameters["start"] = start;
                }

                if (!string.IsNullOrWhiteSpace(end))
                {
                    parameters["end"] = end;
                }

                return new IntentGoal
                {
                    Kind = goal.Kind,
                    Parameters = parameters
                };
            })
            .ToArray();

        error = null;
        return new MediaIntent
        {
            InputPath = intent.InputPath,
            InputPaths = intent.InputPaths,
            Goals = updatedGoals,
            Constraints = intent.Constraints,
            Preferences = intent.Preferences,
            Output = intent.Output
        };
    }

    private static MediaIntent? ApplySubtitleMode(MediaIntent intent, string answer, out string? error)
    {
        var mode = SemanticMediaCatalog.NormalizeSubtitleMode(answer);

        if (string.IsNullOrWhiteSpace(mode))
        {
            error = "Unable to determine whether subtitles should be burned in or attached as a track.";
            return null;
        }

        var goals = intent.Goals
            .Select(goal =>
            {
                if (!string.Equals(goal.Kind, IntentGoalKinds.AddSubtitles, StringComparison.OrdinalIgnoreCase))
                {
                    return goal;
                }

                var parameters = new Dictionary<string, string?>(goal.Parameters, StringComparer.OrdinalIgnoreCase)
                {
                    ["mode"] = mode
                };

                return new IntentGoal
                {
                    Kind = goal.Kind,
                    Parameters = parameters
                };
            })
            .ToArray();

        error = null;
        return new MediaIntent
        {
            InputPath = intent.InputPath,
            InputPaths = intent.InputPaths,
            Goals = goals,
            Constraints = intent.Constraints,
            Preferences = intent.Preferences,
            Output = intent.Output
        };
    }

    private static MediaIntent? ApplyColorFilterStyle(MediaIntent intent, string answer, out string? error)
    {
        var style = SemanticMediaCatalog.NormalizeColorStyle(answer);

        if (string.IsNullOrWhiteSpace(style))
        {
            error = "Unable to determine which color look should be applied.";
            return null;
        }

        var goals = intent.Goals
            .Select(goal =>
            {
                if (!string.Equals(goal.Kind, IntentGoalKinds.ApplyColorFilter, StringComparison.OrdinalIgnoreCase))
                {
                    return goal;
                }

                var parameters = new Dictionary<string, string?>(goal.Parameters, StringComparer.OrdinalIgnoreCase)
                {
                    ["style"] = style
                };

                return new IntentGoal
                {
                    Kind = goal.Kind,
                    Parameters = parameters
                };
            })
            .ToArray();

        error = null;
        return new MediaIntent
        {
            InputPath = intent.InputPath,
            InputPaths = intent.InputPaths,
            Goals = goals,
            Constraints = intent.Constraints,
            Preferences = intent.Preferences,
            Output = intent.Output
        };
    }

    private static MediaIntent? ApplyCropStrategy(
        MediaIntent intent,
        MissingIntentField field,
        string answer,
        out string? error)
    {
        if (!TryParseCropStrategy(answer, out var strategy))
        {
            error = "Unable to determine whether the aspect-ratio change should crop or pad.";
            return null;
        }

        var aspectRatio = field.Parameters.TryGetValue("aspect_ratio", out var value)
            ? value
            : GetAspectRatio(intent);

        if (string.IsNullOrWhiteSpace(aspectRatio))
        {
            error = "No target aspect ratio is available for the crop strategy.";
            return null;
        }

        var goals = intent.Goals.ToList();
        var cropGoal = goals.FirstOrDefault(goal =>
            string.Equals(goal.Kind, IntentGoalKinds.CropFrame, StringComparison.OrdinalIgnoreCase));

        if (cropGoal is null)
        {
            goals.Add(new IntentGoal
            {
                Kind = IntentGoalKinds.CropFrame,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["aspect_ratio"] = aspectRatio,
                    ["strategy"] = strategy
                }
            });
        }
        else
        {
            var updatedGoals = goals
                .Select(goal =>
                {
                    if (!string.Equals(goal.Kind, IntentGoalKinds.CropFrame, StringComparison.OrdinalIgnoreCase))
                    {
                        return goal;
                    }

                    var parameters = new Dictionary<string, string?>(goal.Parameters, StringComparer.OrdinalIgnoreCase)
                    {
                        ["aspect_ratio"] = goal.Get("aspect_ratio") ?? aspectRatio,
                        ["strategy"] = strategy
                    };

                    return new IntentGoal
                    {
                        Kind = goal.Kind,
                        Parameters = parameters
                    };
                })
                .ToList();

            goals = updatedGoals;
        }

        error = null;
        return new MediaIntent
        {
            InputPath = intent.InputPath,
            InputPaths = intent.InputPaths,
            Goals = goals.ToArray(),
            Constraints = intent.Constraints,
            Preferences = intent.Preferences,
            Output = intent.Output
        };
    }

    private static bool NeedsCropStrategy(MediaIntent intent)
    {
        if (HasGoal(intent, IntentGoalKinds.ReframeSocial))
        {
            return false;
        }

        var aspectRatio = GetAspectRatio(intent);

        if (string.IsNullOrWhiteSpace(aspectRatio))
        {
            return false;
        }

        var cropGoal = intent.Goals.FirstOrDefault(goal =>
            string.Equals(goal.Kind, IntentGoalKinds.CropFrame, StringComparison.OrdinalIgnoreCase));

        if (cropGoal is null)
        {
            return true;
        }

        return string.IsNullOrWhiteSpace(cropGoal.Get("strategy"));
    }

    private static string? GetAspectRatio(MediaIntent intent)
    {
        var cropGoal = intent.Goals.FirstOrDefault(goal =>
            string.Equals(goal.Kind, IntentGoalKinds.CropFrame, StringComparison.OrdinalIgnoreCase));

        return cropGoal?.Get("aspect_ratio") ??
               intent.Constraints.FirstOrDefault(constraint =>
                   string.Equals(constraint.Kind, IntentConstraintKinds.AspectRatio, StringComparison.OrdinalIgnoreCase))?.Value;
    }

    private static bool HasGoal(MediaIntent intent, string goalKind)
    {
        return intent.Goals.Any(goal => string.Equals(goal.Kind, goalKind, StringComparison.OrdinalIgnoreCase));
    }

    private static string? GuessPrimaryGoal(MediaIntent intent)
    {
        return intent.Goals.FirstOrDefault()?.Kind;
    }

    private static bool ShouldClarifyPlatform(MediaIntent intent, string instruction, out IReadOnlyList<string> platformOptions)
    {
        platformOptions = Array.Empty<string>();

        if (SemanticIntentHeuristics.AllowsFlexiblePlatformChoice(instruction))
        {
            return false;
        }

        var socialGoal = intent.Goals.FirstOrDefault(goal =>
            string.Equals(goal.Kind, IntentGoalKinds.ReframeSocial, StringComparison.OrdinalIgnoreCase));
        var resolvedPlatform = socialGoal?.Get("platform") ??
                               intent.Constraints.FirstOrDefault(constraint =>
                                   string.Equals(constraint.Kind, IntentConstraintKinds.Compatibility, StringComparison.OrdinalIgnoreCase))?.Value ??
                               intent.Output.Preset;

        if (!string.IsNullOrWhiteSpace(SocialPlatformAliasResolver.Normalize(resolvedPlatform)))
        {
            return false;
        }

        if (socialGoal is null && !SemanticIntentHeuristics.HasReframeSignal(instruction))
        {
            return false;
        }

        var mentionedPresets = SocialPlatformAliasResolver.ParseCandidates(socialGoal?.Get("platform_candidates"));

        if (mentionedPresets.Count == 0)
        {
            mentionedPresets = SemanticIntentHeuristics.DetectMentionedPlatformPresets(instruction);
        }

        if (mentionedPresets.Count == 0 && socialGoal is null)
        {
            return false;
        }

        platformOptions = mentionedPresets;
        return true;
    }

    private static bool TryResolveSelection(IReadOnlyList<string> options, string answer, out string selectedPath)
    {
        selectedPath = string.Empty;
        var normalizedAnswer = answer.Trim();

        if (int.TryParse(normalizedAnswer, out var selectionIndex) &&
            selectionIndex >= 1 &&
            selectionIndex <= options.Count)
        {
            selectedPath = options[selectionIndex - 1];
            return true;
        }

        var matchedPath = options.FirstOrDefault(option =>
            string.Equals(option, normalizedAnswer, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileName(option), normalizedAnswer, StringComparison.OrdinalIgnoreCase));

        if (matchedPath is not null)
        {
            selectedPath = matchedPath;
            return true;
        }

        return false;
    }

    private static string? TryInterpretAnswerAsPath(string answer)
    {
        var trimmed = answer.Trim().Trim('"', '\'');

        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return null;
        }

        return Path.HasExtension(trimmed) || trimmed.Contains(Path.DirectorySeparatorChar) || trimmed.Contains(Path.AltDirectorySeparatorChar)
            ? trimmed
            : null;
    }

    private static MediaIntent NormalizeCandidateInputs(MediaIntent intent)
    {
        var uniquePaths = DeduplicatePaths(intent.GetAllInputPaths());

        return new MediaIntent
        {
            InputPath = uniquePaths.FirstOrDefault(),
            InputPaths = uniquePaths.Skip(1).ToArray(),
            Goals = intent.Goals,
            Constraints = intent.Constraints,
            Preferences = intent.Preferences,
            Output = intent.Output
        };
    }

    private static IReadOnlyList<string> DeduplicatePaths(IEnumerable<string> paths)
    {
        var uniquePaths = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var path in paths)
        {
            var normalized = NormalizePath(path);

            if (string.IsNullOrWhiteSpace(normalized) || !seen.Add(normalized))
            {
                continue;
            }

            uniquePaths.Add(path.Trim().Trim('"', '\''));
        }

        return uniquePaths;
    }

    private static string NormalizePath(string path)
    {
        var trimmed = path.Trim().Trim('"', '\'');

        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return string.Empty;
        }

        try
        {
            return Path.GetFullPath(trimmed);
        }
        catch
        {
            return trimmed;
        }
    }

    private static bool TryExtractTimeRange(string answer, out string? start, out string? end)
    {
        if (SemanticIntentHeuristics.TryExtractTimeRange(answer, out start, out end))
        {
            return true;
        }

        var timestamps = TimestampRegex.Matches(answer)
            .Select(match => match.Value)
            .Take(2)
            .ToArray();

        if (timestamps.Length == 2)
        {
            start = timestamps[0];
            end = timestamps[1];
            return true;
        }

        start = null;
        end = null;
        return false;
    }

    private static bool TryParseCropStrategy(string answer, out string? strategy)
    {
        var normalized = answer.Trim().ToLowerInvariant();

        if (normalized.Contains("crop", StringComparison.Ordinal) ||
            normalized.Contains("cortar", StringComparison.Ordinal) ||
            normalized.Contains("cut", StringComparison.Ordinal) ||
            normalized.Contains("laterais", StringComparison.Ordinal) ||
            normalized.Contains("sides", StringComparison.Ordinal))
        {
            strategy = "crop";
            return true;
        }

        if (normalized.Contains("pad", StringComparison.Ordinal) ||
            normalized.Contains("padding", StringComparison.Ordinal) ||
            normalized.Contains("barras", StringComparison.Ordinal) ||
            normalized.Contains("bars", StringComparison.Ordinal) ||
            normalized.Contains("margins", StringComparison.Ordinal))
        {
            strategy = "pad";
            return true;
        }

        strategy = null;
        return false;
    }

    private static bool TryResolvePlatformSelection(IReadOnlyList<string> options, string answer, out string selectedPreset)
    {
        selectedPreset = string.Empty;
        var normalizedAnswer = answer.Trim();

        if (int.TryParse(normalizedAnswer, out var selectionIndex) &&
            selectionIndex >= 1 &&
            selectionIndex <= options.Count)
        {
            selectedPreset = SocialPlatformAliasResolver.Normalize(options[selectionIndex - 1]) ?? options[selectionIndex - 1];
            return true;
        }

        var normalizedPreset = SocialPlatformAliasResolver.Normalize(normalizedAnswer);

        if (normalizedPreset is null)
        {
            return false;
        }

        if (options.Count > 0 &&
            !options.Select(option => SocialPlatformAliasResolver.Normalize(option) ?? option)
                .Contains(normalizedPreset, StringComparer.OrdinalIgnoreCase))
        {
            return false;
        }

        selectedPreset = normalizedPreset;
        return true;
    }

    private static string BuildError(string language, string fieldId)
    {
        var isPortuguese = string.Equals(language, "pt-BR", StringComparison.OrdinalIgnoreCase);

        return fieldId switch
        {
            ConversationFieldIds.InputPath => isPortuguese
                ? "Não consegui identificar o arquivo de vídeo na resposta."
                : "I could not determine the video file from that answer.",
            ConversationFieldIds.SelectedInputPath => isPortuguese
                ? "Não consegui associar a resposta a um dos vídeos encontrados."
                : "I could not match that answer to one of the detected videos.",
            ConversationFieldIds.PlatformPreset => isPortuguese
                ? "Não consegui identificar qual plataforma você quer usar."
                : "I could not determine which platform you want to use.",
            ConversationFieldIds.TrimRange => isPortuguese
                ? "Não consegui identificar o intervalo de tempo na resposta."
                : "I could not determine the time range from that answer.",
            ConversationFieldIds.CropStrategy => isPortuguese
                ? "Não consegui identificar se você prefere corte ou barras."
                : "I could not determine whether you want cropping or padding.",
            ConversationFieldIds.SubtitleMode => isPortuguese
                ? "Não consegui identificar se a legenda deve ser queimada ou anexada como faixa."
                : "I could not determine whether the subtitles should be burned in or attached as a track.",
            ConversationFieldIds.ColorFilterStyle => isPortuguese
                ? "Não consegui identificar qual visual de cor você quer."
                : "I could not determine which color look you want.",
            _ => isPortuguese
                ? "Não consegui usar essa resposta para continuar."
                : "I could not use that answer to continue."
        };
    }
}
