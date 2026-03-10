using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.Domain.Planning;
using Vexor.Planning.Presets;

namespace Vexor.Planning;

public sealed class GoalPlannerContext
{
    private static readonly IReadOnlyList<string> DefaultGlobalOptions = ["-hide_banner", "-y"];

    private readonly List<PlanStep> _steps = [];
    private readonly List<string> _notes = [];
    private readonly List<string> _globalOptions = [.. DefaultGlobalOptions];
    private readonly List<string> _videoFilters = [];
    private readonly List<string> _audioFilters = [];
    private readonly List<string> _mapOptions = [];
    private readonly List<string> _codecOptions = [];
    private readonly List<string> _outputOptions = [];
    private readonly HashSet<string> _outputTags = new(StringComparer.OrdinalIgnoreCase);

    private string? _outputPath;
    private string? _containerFormat;
    private string? _videoCodec;
    private string? _audioCodec;
    private string? _preset;
    private string? _filterComplex;

    public GoalPlannerContext(MediaIntent intent, MediaProfile? mediaProfile)
    {
        Intent = intent;
        MediaProfile = mediaProfile;
        Inputs = intent.GetAllInputPaths()
            .Select(path => new ExecutionInput { Path = path })
            .ToList();
        _outputPath = intent.Output.Path;
        _containerFormat = intent.Output.ContainerFormat;
        _videoCodec = intent.Output.VideoCodec;
        _audioCodec = intent.Output.AudioCodec;
        _preset = intent.Output.Preset;
    }

    public MediaIntent Intent { get; }

    public MediaProfile? MediaProfile { get; }

    public List<ExecutionInput> Inputs { get; }

    public SocialPresetDefinition? ActivePreset { get; set; }

    public IReadOnlyList<PlanStep> Steps => _steps;

    public IReadOnlyList<string> Notes => _notes;

    public IReadOnlyList<string> GlobalOptions => _globalOptions;

    public IReadOnlyList<string> VideoFilters => _videoFilters;

    public IReadOnlyList<string> AudioFilters => _audioFilters;

    public IReadOnlyList<string> MapOptions => _mapOptions;

    public IReadOnlyList<string> CodecOptions => _codecOptions;

    public IReadOnlyList<string> OutputOptions => _outputOptions;

    public bool DisableAudio { get; private set; }

    public bool DisableVideo { get; private set; }

    public string? ContainerFormat => _containerFormat;

    public string? VideoCodec => _videoCodec;

    public string? AudioCodec => _audioCodec;

    public string? Preset => _preset;

    public string? FilterComplex => _filterComplex;

    public void AddStep(string goalKind, string title, string summary)
    {
        _steps.Add(new PlanStep
        {
            Order = _steps.Count + 1,
            GoalKind = goalKind,
            Title = title,
            Summary = summary
        });
    }

    public void AddNote(string note)
    {
        if (!string.IsNullOrWhiteSpace(note))
        {
            _notes.Add(note.Trim());
        }
    }

    public void AddVideoFilter(string filter)
    {
        if (!string.IsNullOrWhiteSpace(filter))
        {
            _videoFilters.Add(filter);
        }
    }

    public void AddAudioFilter(string filter)
    {
        if (!string.IsNullOrWhiteSpace(filter))
        {
            _audioFilters.Add(filter);
        }
    }

    public void SetFilterComplex(string filterComplex)
    {
        _filterComplex = filterComplex;
    }

    public void AddGlobalOptions(params string[] values)
    {
        _globalOptions.AddRange(values);
    }

    public int AddInput(string path, params string[] options)
    {
        var input = new ExecutionInput
        {
            Path = path,
            Options = options
        };

        Inputs.Add(input);
        return Inputs.Count - 1;
    }

    public void AddMapOptions(params string[] values)
    {
        _mapOptions.AddRange(values);
    }

    public void AddCodecOptions(params string[] values)
    {
        _codecOptions.AddRange(values);
    }

    public void AddOutputOptions(params string[] values)
    {
        _outputOptions.AddRange(values);
    }

    public void SetContainerFormat(string format)
    {
        _containerFormat = format;
    }

    public void SetOutputPath(string outputPath)
    {
        _outputPath = outputPath;
    }

    public void SetVideoCodec(string codec)
    {
        _videoCodec = codec;
    }

    public void SetAudioCodec(string codec)
    {
        _audioCodec = codec;
    }

    public void SetPreset(string preset)
    {
        _preset = preset;
    }

    public void AddOutputTag(string tag)
    {
        if (!string.IsNullOrWhiteSpace(tag))
        {
            _outputTags.Add(PlanningUtilities.NormalizeKey(tag));
        }
    }

    public void RemoveAudio()
    {
        DisableAudio = true;
    }

    public void RemoveVideo()
    {
        DisableVideo = true;
    }

    public string? FindConstraintValue(string kind)
    {
        return Intent.Constraints.FirstOrDefault(constraint =>
            string.Equals(constraint.Kind, kind, StringComparison.OrdinalIgnoreCase))?.Value;
    }

    public string? FindPreferenceValue(string kind)
    {
        return Intent.Preferences.FirstOrDefault(preference =>
            string.Equals(preference.Kind, kind, StringComparison.OrdinalIgnoreCase))?.Value;
    }

    public bool HasGoal(string kind)
    {
        return Intent.Goals.Any(goal => string.Equals(goal.Kind, kind, StringComparison.OrdinalIgnoreCase));
    }

    public ExecutionPlan BuildPlan()
    {
        var primaryInput = Inputs.FirstOrDefault()?.Path ?? "output";
        var outputFormat = _containerFormat ?? "mp4";
        var suffix = _outputTags.Count == 0 ? null : string.Join('_', _outputTags);
        var resolvedOutputPath = _outputPath ?? PlanningUtilities.BuildOutputPath(primaryInput, suffix, outputFormat);

        var outputTarget = new OutputTarget
        {
            Path = resolvedOutputPath,
            ContainerFormat = outputFormat,
            VideoCodec = DisableVideo ? null : _videoCodec,
            AudioCodec = DisableAudio ? null : _audioCodec,
            Preset = _preset
        };

        var draftPlan = new ExecutionPlan
        {
            Description = _steps.Count == 0
                ? "No media transformations were planned."
                : string.Join(" -> ", _steps.Select(step => step.Title)),
            Inputs = Inputs.ToArray(),
            Steps = _steps.ToArray(),
            Notes = _notes.ToArray(),
            GlobalOptions = _globalOptions.ToArray(),
            FilterComplex = _filterComplex,
            VideoFilters = _videoFilters.ToArray(),
            AudioFilters = _audioFilters.ToArray(),
            MapOptions = _mapOptions.ToArray(),
            CodecOptions = BuildResolvedCodecOptions(),
            OutputOptions = BuildResolvedOutputOptions(outputFormat),
            Output = outputTarget
        };

        return PlanNormalizer.Normalize(draftPlan);
    }

    private IReadOnlyList<string> BuildResolvedCodecOptions()
    {
        var options = new List<string>();

        if (DisableVideo)
        {
            options.Add("-vn");
        }
        else if (!string.IsNullOrWhiteSpace(_videoCodec))
        {
            options.AddRange(["-c:v", _videoCodec]);
        }

        if (DisableAudio)
        {
            options.Add("-an");
        }
        else if (!string.IsNullOrWhiteSpace(_audioCodec))
        {
            options.AddRange(["-c:a", _audioCodec]);
        }

        options.AddRange(_codecOptions);
        return options;
    }

    private IReadOnlyList<string> BuildResolvedOutputOptions(string outputFormat)
    {
        var options = new List<string>(_outputOptions);

        if (string.Equals(outputFormat, "mp4", StringComparison.OrdinalIgnoreCase))
        {
            options.AddRange(["-movflags", "+faststart"]);
        }

        return options;
    }
}
