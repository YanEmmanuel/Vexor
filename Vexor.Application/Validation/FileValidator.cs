using System.Text.RegularExpressions;
using Vexor.Abstractions;
using Vexor.Domain.Intent;

namespace Vexor.Validation;

public sealed class FileValidator : IFileValidator
{
    private static readonly Regex ResolutionRegex = new(
        @"^(?:\d{3,4}p|\d{2,5}x\d{2,5})$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly IReadOnlySet<string> SupportedOutputFormats = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "mp4",
        "mov",
        "mkv",
        "webm",
        "mp3",
        "wav",
        "aac",
        "m4a",
        "flac",
        "gif",
        "jpg",
        "jpeg",
        "png"
    };

    private readonly IFileSystem _fileSystem;

    public FileValidator(IFileSystem fileSystem)
    {
        _fileSystem = fileSystem;
    }

    public ValidationResult<MediaIntent> Validate(MediaIntent intent)
    {
        var errors = new List<string>();
        var normalizedGoals = new List<IntentGoal>(intent.Goals.Count);

        foreach (var inputPath in intent.GetAllInputPaths())
        {
            if (!_fileSystem.FileExists(inputPath))
            {
                errors.Add($"Input file '{inputPath}' does not exist.");
            }
        }

        foreach (var goal in intent.Goals)
        {
            if (string.Equals(goal.Kind, IntentGoalKinds.TrimTime, StringComparison.OrdinalIgnoreCase))
            {
                var startValid = TimestampUtility.TryNormalize(goal.Get("start"), out var normalizedStart, out var start);
                var endValid = TimestampUtility.TryNormalize(goal.Get("end"), out var normalizedEnd, out var end);

                if (!startValid)
                {
                    errors.Add($"Invalid trim start time '{goal.Get("start")}'. Use seconds, mm:ss, or hh:mm:ss.");
                }

                if (!endValid)
                {
                    errors.Add($"Invalid trim end time '{goal.Get("end")}'. Use seconds, mm:ss, or hh:mm:ss.");
                }

                if (startValid && endValid && end <= start)
                {
                    errors.Add("Trim end time must be greater than start time.");
                }

                normalizedGoals.Add(new IntentGoal
                {
                    Kind = goal.Kind,
                    Parameters = new Dictionary<string, string?>(goal.Parameters, StringComparer.OrdinalIgnoreCase)
                    {
                        ["start"] = normalizedStart,
                        ["end"] = normalizedEnd
                    }
                });
                continue;
            }

            if (string.Equals(goal.Kind, IntentGoalKinds.Resize, StringComparison.OrdinalIgnoreCase) &&
                !ResolutionRegex.IsMatch(goal.Get("resolution") ?? string.Empty))
            {
                errors.Add($"Unsupported resolution '{goal.Get("resolution")}'. Use values like 720p or 1280x720.");
            }

            if (string.Equals(goal.Kind, IntentGoalKinds.BurnSubtitles, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(goal.Kind, IntentGoalKinds.AttachSubtitles, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(goal.Kind, IntentGoalKinds.AddSubtitles, StringComparison.OrdinalIgnoreCase))
            {
                var subtitleFile = goal.Get("subtitle_file");

                if (string.IsNullOrWhiteSpace(subtitleFile) || !_fileSystem.FileExists(subtitleFile))
                {
                    errors.Add($"{goal.Kind} requires an existing subtitle file.");
                }
            }

            normalizedGoals.Add(goal);
        }

        var requestedFormat = intent.Output.ContainerFormat ??
                              intent.Constraints.FirstOrDefault(constraint =>
                                  string.Equals(constraint.Kind, IntentConstraintKinds.OutputFormat, StringComparison.OrdinalIgnoreCase))?.Value;

        if (!string.IsNullOrWhiteSpace(requestedFormat) && !SupportedOutputFormats.Contains(requestedFormat))
        {
            errors.Add($"Unsupported output format '{requestedFormat}'. Supported formats: {string.Join(", ", SupportedOutputFormats)}.");
        }

        if (errors.Count > 0)
        {
            return ValidationResult<MediaIntent>.Failure(errors);
        }

        return ValidationResult<MediaIntent>.Success(new MediaIntent
        {
            InputPath = intent.InputPath,
            InputPaths = intent.InputPaths,
            Goals = normalizedGoals,
            Constraints = intent.Constraints,
            Preferences = intent.Preferences,
            Output = intent.Output
        });
    }
}
