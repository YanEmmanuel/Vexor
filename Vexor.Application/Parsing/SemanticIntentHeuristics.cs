using System.Text.RegularExpressions;
using Vexor.Domain.Intent;
using Vexor.Domain.Semantics;

namespace Vexor.IntentParsing;

internal static class SemanticIntentHeuristics
{
    private const string FileToken = "\"[^\"]+\\.[a-z0-9]{2,5}\"|'[^']+\\.[a-z0-9]{2,5}'|\\S+\\.[a-z0-9]{2,5}";

    private static readonly Regex FileRegex = new(
        FileToken,
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex OutputFormatRegex = new(
        "\\b(?:to|into|para|em)\\s+(?<format>mp4|mov|mkv|webm|mp3|wav|aac|m4a|flac|gif|jpg|jpeg|png)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ResolutionRegex = new(
        "\\b(?<resolution>\\d{3,4}p|\\d{2,5}x\\d{2,5})\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AspectRatioRegex = new(
        "\\b(?<ratio>\\d{1,2}:\\d{1,2})\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex TimeRangeRegex = new(
        "\\b(?:from|de|do)?\\s*(?<start>\\d{1,2}:\\d{2}(?::\\d{2})?|\\d{1,4})\\s*(?:seconds?|secs?|segundos?)?\\s*(?:to|until|ate|at\\u00E9|aos?)\\s*(?<end>\\d{1,2}:\\d{2}(?::\\d{2})?|\\d{1,4})\\s*(?:seconds?|secs?|segundos?)?\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex TimePointRegex = new(
        "\\b(?:at|on|em)\\s+(?<time>\\d{1,2}:\\d{2}(?::\\d{2})?)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ExtractAudioCueRegex = new(
        "\\b(?:extract|rip|extraia|extrair|extrai|just\\s+the\\s+audio|audio\\s+only|somente\\s+o\\s+\\u00E1udio|s\\u00F3\\s+o\\s+\\u00E1udio)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AudioWordRegex = new(
        "\\b(?:audio|\\u00E1udio)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex TrimCueRegex = new(
        "\\b(?:cut|trim|clip|corte|cortar|recortar|trecho)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ImplicitLeadingTrimRegex = new(
        "\\b(?:from\\s+(?:the\\s+)?(?:beginning|start)|do\\s+come[cç]o|do\\s+in[ií]cio|desde\\s+o\\s+come[cç]o|s[oó]\\s+o\\s+come[cç]o)\\b\\s*(?:to|until|at\\u00E9)?\\s*(?<approx>about|around|roughly|approximately|mais\\s+ou\\s+menos|uns?)?\\s*(?<duration>\\d{1,2}:\\d{2}(?::\\d{2})?|\\d{1,4})\\s*(?:seconds?|secs?|segundos?)?\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex FirstDurationTrimRegex = new(
        "\\b(?:only|just|keep\\s+just|keep\\s+only|deixa\\s+s[oó]|deixe\\s+s[oó]|s[oó]|somente|apenas)\\s+(?:the\\s+first|os\\s+primeiros?)\\s+(?<approx>about|around|roughly|approximately|mais\\s+ou\\s+menos|uns?)?\\s*(?<duration>\\d{1,2}:\\d{2}(?::\\d{2})?|\\d{1,4})\\s*(?:seconds?|secs?|segundos?)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ShortenToDurationRegex = new(
        "\\b(?:trim(?:\\s+it)?|shorten(?:\\s+it)?|cut(?:\\s+it)?|cortar|encurtar|encurte|encurta)\\b(?:.*?\\b(?:to|para))\\s*(?<approx>about|around|roughly|approximately|mais\\s+ou\\s+menos|uns?)?\\s*(?<duration>\\d{1,2}:\\d{2}(?::\\d{2})?|\\d{1,4})\\s*(?:seconds?|secs?|segundos?)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex CropCueRegex = new(
        "\\b(?:crop|cropar|recortar|recorte)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex PadCueRegex = new(
        "\\b(?:pad|padding|bars|barras|bordas|letterbox|pillarbox|add\\s+padding|adicionar\\s+barras)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ResizeCueRegex = new(
        "\\b(?:resize|scale|redimensione|redimensionar|redimensiona)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex SocialVerticalCueRegex = new(
        "\\b(?:vertical|portrait|verticalize|verticalizar|vertcal|em\\s+p[ée]|formato\\s+vertical)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ShortFormCueRegex = new(
        "\\b(?:short[\\s-]?form(?:\\s+friendly)?|social[\\s-]?media\\s+friendly|vertical\\s+social|bom\\s+pra\\s+reels|bom\\s+para\\s+reels|bom\\s+pra\\s+tiktok|bom\\s+para\\s+tiktok|ideal\\s+para\\s+reels|ideal\\s+para\\s+tiktok)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ReduceSizeCueRegex = new(
        "\\b(?:compress|shrink|reduce|smaller|lighter|make\\s+it\\s+lighter|not\\s+too\\s+heavy|comprimir|comprima|reduza|menor|pequeno|leve|bem\\s+leve|deixa\\s+leve|sem\\s+ficar\\s+pesado\\s+demais|compat\\u00EDvel|compativel)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex CropSafetyCueRegex = new(
        "sem\\s+cortar\\s+coisa\\s+importante|sem\\s+cortar\\s+partes?\\s+importantes?|sem\\s+ficar\\s+estranho|without\\s+cropping\\s+important\\s+parts|don't\\s+crop\\s+important\\s+parts|without\\s+cropping\\s+anything\\s+important",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex MuteCueRegex = new(
        "\\b(?:mute|muted|without\\s+audio|no\\s+audio|sem\\s+audio|silenciar|silencia|mudo)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex GifCueRegex = new(
        "\\bgif\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ThumbnailCueRegex = new(
        "\\b(?:thumbnail|cover|poster|snapshot|preview|miniatura|capa)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ConcatCueRegex = new(
        "\\b(?:concat|concatenate|combine|join|stitch|juntar|unir|concatenar)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex BurnSubtitleCueRegex = new(
        "\\b(?:subtitles?|legendas?)\\b.*\\b(?:burn|embed|hardcode|queimar|gravar)\\b|\\b(?:burn|embed|hardcode|queimar|gravar)\\b.*\\b(?:subtitles?|legendas?)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AttachSubtitleCueRegex = new(
        "\\b(?:attach|inject|add|include|mux|soft|selectable|track|faixa|anexar|injetar|adicionar|incluir|muxar|selecion[aá]vel)\\b.*\\b(?:subtitles?|legendas?)\\b|\\b(?:subtitles?|legendas?)\\b.*\\b(?:attach|inject|add|include|mux|soft|selectable|track|faixa|anexar|injetar|adicionar|incluir|muxar|selecion[aá]vel)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex AddSubtitleCueRegex = new(
        "\\b(?:add|put|include|place|coloca|colocar|bota|botar|adiciona|adicionar|p[oõ]e|por)\\b.*\\b(?:subtitles?|legendas?)\\b|\\b(?:subtitles?|legendas?)\\b.*\\b(?:add|put|include|place|coloca|colocar|bota|botar|adiciona|adicionar|p[oõ]e|por)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex ColorFilterCueRegex = new(
        "\\b(?:color\\s+filter|colour\\s+filter|color\\s+grade|color\\s+grading|look|visual|filtro\\s+de\\s+cor|grade\\s+de\\s+cor|tratamento\\s+de\\s+cor)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex SubtitleLanguageRegex = new(
        "\\b(?:in|em)\\s+(?<language>portuguese|portugu[eê]s|pt-br|english|ingl[eê]s|ingles|spanish|espanhol|french|franc[eê]s|frances|german|alem[aã]o|alemao|japanese|japon[eê]s|japones)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex FfmpegArgsDirectiveRegex = BuildDirectiveRegex(
        "ffmpeg\\s+args?",
        "raw\\s+ffmpeg(?:\\s+args?)?",
        "ffmpeg\\s+options?",
        "op[cç][õo]es\\s+ffmpeg");

    private static readonly Regex GlobalOptionsDirectiveRegex = BuildDirectiveRegex(
        "global\\s+options?",
        "ffmpeg\\s+global\\s+options?",
        "op[cç][õo]es\\s+globais(?:\\s+do\\s+ffmpeg)?");

    private static readonly Regex VideoFilterDirectiveRegex = BuildDirectiveRegex(
        "video\\s+filter",
        "ffmpeg\\s+video\\s+filter",
        "filtro\\s+de\\s+v[ií]deo");

    private static readonly Regex AudioFilterDirectiveRegex = BuildDirectiveRegex(
        "audio\\s+filter",
        "ffmpeg\\s+audio\\s+filter",
        "filtro\\s+de\\s+[áa]udio");

    private static readonly Regex FilterComplexDirectiveRegex = BuildDirectiveRegex(
        "filter[_\\s-]?complex",
        "ffmpeg\\s+filter[_\\s-]?complex");

    private static readonly Regex QualityBalancedRegex = new(
        "balanced|keep\\s+quality|without\\s+(?:ruining|destroying)\\s+quality|without\\s+losing\\s+too\\s+much\\s+quality|lighter\\s+but\\s+still\\s+good|sem\\s+perder\\s+muita\\s+qualidade|sem\\s+destruir\\s+a\\s+qualidade|qualidade\\s+equilibrada|sem\\s+ficar\\s+horroroso|sem\\s+ficar\\s+estranho",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex QualityHighRegex = new(
        "best\\s+quality|highest\\s+quality|high\\s+quality|alta\\s+qualidade|m\\u00E1xima\\s+qualidade|maxima\\s+qualidade",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex QualitySmallRegex = new(
        "smallest|tiny|minimum\\s+size|max\\s+compression|menor\\s+tamanho",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex WhatsappRegex = new(
        "\\b(?:whatsapp|zap)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex DiscordRegex = new(
        "\\bdiscord\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly HashSet<string> SubtitleExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".srt", ".ass", ".ssa", ".vtt"
    };

    private const string DefaultApproximateTrimToleranceSeconds = "0.5";

    private static readonly IReadOnlyList<Regex> AdvancedDirectiveRegexes =
    [
        FfmpegArgsDirectiveRegex,
        GlobalOptionsDirectiveRegex,
        VideoFilterDirectiveRegex,
        AudioFilterDirectiveRegex,
        FilterComplexDirectiveRegex
    ];

    public static MediaIntent BuildHeuristicIntent(string instruction)
    {
        var normalized = instruction.Trim();
        var inputPaths = ExtractMediaFiles(normalized);
        var goals = DetectGoals(normalized);
        var constraints = DetectConstraints(normalized);
        var preferences = DetectPreferences(normalized);
        var preset = DetectPreset(normalized);
        var outputFormat = ExtractOutputFormat(normalized);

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

    public static IReadOnlyList<string> ExtractMediaFiles(string instruction)
    {
        return FileRegex.Matches(instruction)
            .Select(match => CleanToken(match.Value))
            .Where(path => !SubtitleExtensions.Contains(Path.GetExtension(path)))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static string? ExtractSubtitleFile(string instruction)
    {
        return FileRegex.Matches(instruction)
            .Select(match => CleanToken(match.Value))
            .FirstOrDefault(path => SubtitleExtensions.Contains(Path.GetExtension(path)));
    }

    public static string? ExtractSubtitleLanguage(string instruction)
    {
        var match = SubtitleLanguageRegex.Match(instruction);

        if (!match.Success)
        {
            var normalized = instruction.ToLowerInvariant();

            if (normalized.Contains("portugu", StringComparison.Ordinal))
            {
                return "por";
            }

            if (normalized.Contains("english", StringComparison.Ordinal) ||
                normalized.Contains("ingl", StringComparison.Ordinal))
            {
                return "eng";
            }

            if (normalized.Contains("espanh", StringComparison.Ordinal) ||
                normalized.Contains("spanish", StringComparison.Ordinal))
            {
                return "spa";
            }

            if (normalized.Contains("franc", StringComparison.Ordinal) ||
                normalized.Contains("french", StringComparison.Ordinal))
            {
                return "fra";
            }

            if (normalized.Contains("alem", StringComparison.Ordinal) ||
                normalized.Contains("german", StringComparison.Ordinal))
            {
                return "deu";
            }

            if (normalized.Contains("japon", StringComparison.Ordinal) ||
                normalized.Contains("japanese", StringComparison.Ordinal))
            {
                return "jpn";
            }

            return null;
        }

        return NormalizeLanguageCode(match.Groups["language"].Value);
    }

    public static string? ExtractOutputFormat(string instruction)
    {
        var match = OutputFormatRegex.Match(instruction);
        return match.Success ? match.Groups["format"].Value.ToLowerInvariant() : null;
    }

    public static string? ExtractResolution(string instruction)
    {
        var match = ResolutionRegex.Match(instruction);
        return match.Success ? match.Groups["resolution"].Value.ToLowerInvariant() : null;
    }

    public static string? ExtractAspectRatio(string instruction)
    {
        var match = AspectRatioRegex.Match(instruction);
        return match.Success ? match.Groups["ratio"].Value : null;
    }

    public static bool TryExtractTimeRange(string instruction, out string? start, out string? end)
    {
        var match = TimeRangeRegex.Match(instruction);

        if (!match.Success)
        {
            start = null;
            end = null;
            return false;
        }

        start = match.Groups["start"].Value;
        end = match.Groups["end"].Value;
        return true;
    }

    public static string? ExtractTimePoint(string instruction)
    {
        var match = TimePointRegex.Match(instruction);
        return match.Success ? match.Groups["time"].Value : null;
    }

    public static string? DetectPreset(string instruction)
    {
        var socialPreset = SocialPlatformAliasResolver.ResolvePreset(instruction, allowInstagramShortcut: HasShortFormContext(instruction));

        if (!string.IsNullOrWhiteSpace(socialPreset))
        {
            return socialPreset;
        }

        if (WhatsappRegex.IsMatch(instruction))
        {
            return SocialPresetNames.Whatsapp;
        }

        if (DiscordRegex.IsMatch(instruction))
        {
            return SocialPresetNames.Discord;
        }

        return null;
    }

    public static string? DetectQualityPreference(string instruction)
    {
        if (QualityHighRegex.IsMatch(instruction))
        {
            return "high";
        }

        if (QualityBalancedRegex.IsMatch(instruction))
        {
            return "balanced";
        }

        if (QualitySmallRegex.IsMatch(instruction))
        {
            return "small";
        }

        return null;
    }

    public static string? DetectColorFilterStyle(string instruction)
    {
        return SemanticMediaCatalog.NormalizeColorStyle(instruction);
    }

    public static bool HasParserSignals(string instruction)
    {
        return ExtractMediaFiles(instruction).Count > 0 ||
               !string.IsNullOrWhiteSpace(ExtractOutputFormat(instruction)) ||
               !string.IsNullOrWhiteSpace(ExtractResolution(instruction)) ||
               !string.IsNullOrWhiteSpace(ExtractAspectRatio(instruction)) ||
               TryExtractTimeRange(instruction, out _, out _) ||
               TryExtractImplicitTrimGoal(instruction, out _) ||
               ExtractAudioCueRegex.IsMatch(instruction) ||
               ReduceSizeCueRegex.IsMatch(instruction) ||
               ThumbnailCueRegex.IsMatch(instruction) ||
               AttachSubtitleCueRegex.IsMatch(instruction) ||
               AddSubtitleCueRegex.IsMatch(instruction) ||
               ColorFilterCueRegex.IsMatch(instruction) ||
               HasAdvancedDirective(instruction) ||
               HasReframeSignal(instruction);
    }

    public static IReadOnlyList<string> DetectMentionedPlatformPresets(string instruction)
    {
        return SocialPlatformAliasResolver.DetectMentionedPresets(instruction, allowInstagramShortcut: HasShortFormContext(instruction));
    }

    public static bool AllowsFlexiblePlatformChoice(string instruction)
    {
        return SocialPlatformAliasResolver.AllowsFlexibleChoice(instruction);
    }

    public static bool PrefersSaferCrop(string instruction)
    {
        return CropSafetyCueRegex.IsMatch(instruction);
    }

    public static bool HasReframeSignal(string instruction)
    {
        return HasVerticalOrientationCue(instruction) ||
               string.Equals(ExtractAspectRatio(instruction), "9:16", StringComparison.OrdinalIgnoreCase) ||
               DetectMentionedPlatformPresets(instruction).Count > 0 ||
               HasShortFormCue(instruction);
    }

    public static string? DetectCropSafetyPreference(string instruction)
    {
        return PrefersSaferCrop(instruction) ? "high" : null;
    }

    public static string? DetectFlexibilityPreference(string instruction)
    {
        return AllowsFlexiblePlatformChoice(instruction) ? "high" : null;
    }

    public static IReadOnlyList<IntentGoal> DetectGoals(string instruction)
    {
        var candidates = new List<(int Index, IntentGoal Goal)>();
        var outputFormat = ExtractOutputFormat(instruction);
        var resolution = ExtractResolution(instruction);
        var aspectRatio = ExtractAspectRatio(instruction);
        var preset = DetectPreset(instruction);
        var mentionedPlatforms = DetectMentionedPlatformPresets(instruction);
        var hasVerticalCue = HasVerticalOrientationCue(instruction);
        var hasShortFormCue = HasShortFormCue(instruction);
        var subtitleFile = ExtractSubtitleFile(instruction);
        var subtitleLanguage = ExtractSubtitleLanguage(instruction);
        var colorFilterStyle = DetectColorFilterStyle(instruction);
        var advancedGoal = TryBuildAdvancedFfmpegGoal(instruction);

        if (ExtractAudioCueRegex.Match(instruction) is { Success: true } extractCue &&
            AudioWordRegex.IsMatch(instruction))
        {
            candidates.Add((extractCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.ExtractAudio,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["format"] = outputFormat
                }
            }));
        }

        if (TryExtractTimeRange(instruction, out var start, out var end))
        {
            var match = TimeRangeRegex.Match(instruction);
            candidates.Add((match.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.TrimTime,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["start"] = start,
                    ["end"] = end
                }
            }));
        }
        else if (TryExtractImplicitTrimGoalInternal(instruction, out var trimIndex, out var trimGoal) &&
                 trimGoal is not null)
        {
            candidates.Add((trimIndex, trimGoal));
        }

        if (CropCueRegex.Match(instruction) is { Success: true } cropCue &&
            !string.IsNullOrWhiteSpace(aspectRatio))
        {
            candidates.Add((cropCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.CropFrame,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["aspect_ratio"] = aspectRatio,
                    ["strategy"] = "crop"
                }
            }));
        }

        if (PadCueRegex.Match(instruction) is { Success: true } padCue &&
            !string.IsNullOrWhiteSpace(aspectRatio))
        {
            candidates.Add((padCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.CropFrame,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["aspect_ratio"] = aspectRatio,
                    ["strategy"] = "pad"
                }
            }));
        }

        if (ResizeCueRegex.Match(instruction) is { Success: true } resizeCue &&
            !string.IsNullOrWhiteSpace(resolution))
        {
            candidates.Add((resizeCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.Resize,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["resolution"] = resolution
                }
            }));
        }

        if (ShouldReduceSize(instruction))
        {
            candidates.Add((ReduceSizeCueRegex.Match(instruction).Index, new IntentGoal
            {
                Kind = IntentGoalKinds.ReduceSize
            }));
        }

        if (ShouldInferSocialReframeGoal(preset, mentionedPlatforms, hasVerticalCue, hasShortFormCue))
        {
            candidates.Add((FindSocialCueIndex(instruction, preset, mentionedPlatforms), BuildSocialReframeGoal(
                preset,
                mentionedPlatforms,
                aspectRatio,
                hasVerticalCue,
                hasShortFormCue)));
        }

        if (MuteCueRegex.Match(instruction) is { Success: true } muteCue)
        {
            candidates.Add((muteCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.MuteAudio
            }));
        }

        if (GifCueRegex.Match(instruction) is { Success: true } gifCue)
        {
            candidates.Add((gifCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.CreateGif
            }));
        }

        if (ThumbnailCueRegex.Match(instruction) is { Success: true } thumbnailCue)
        {
            candidates.Add((thumbnailCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.GenerateThumbnail,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["time"] = ExtractTimePoint(instruction)
                }
            }));
        }

        var mediaFiles = ExtractMediaFiles(instruction);

        if (ConcatCueRegex.Match(instruction) is { Success: true } concatCue && mediaFiles.Count >= 2)
        {
            candidates.Add((concatCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.ConcatClips
            }));
        }

        if (BurnSubtitleCueRegex.Match(instruction) is { Success: true } burnCue &&
            !string.IsNullOrWhiteSpace(subtitleFile))
        {
            candidates.Add((burnCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.BurnSubtitles,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["subtitle_file"] = subtitleFile
                }
            }));
        }

        if (AttachSubtitleCueRegex.Match(instruction) is { Success: true } attachCue &&
            !string.IsNullOrWhiteSpace(subtitleFile))
        {
            candidates.Add((attachCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.AttachSubtitles,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["subtitle_file"] = subtitleFile,
                    ["language"] = subtitleLanguage
                }
            }));
        }

        if (!BurnSubtitleCueRegex.IsMatch(instruction) &&
            !AttachSubtitleCueRegex.IsMatch(instruction) &&
            AddSubtitleCueRegex.Match(instruction) is { Success: true } addSubtitleCue &&
            !string.IsNullOrWhiteSpace(subtitleFile))
        {
            candidates.Add((addSubtitleCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.AddSubtitles,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["subtitle_file"] = subtitleFile,
                    ["language"] = subtitleLanguage
                }
            }));
        }

        if (ColorFilterCueRegex.Match(instruction) is { Success: true } colorCue)
        {
            var parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(colorFilterStyle))
            {
                parameters["style"] = colorFilterStyle;
            }

            candidates.Add((colorCue.Index, new IntentGoal
            {
                Kind = IntentGoalKinds.ApplyColorFilter,
                Parameters = parameters
            }));
        }

        if (ShouldConvertFormat(instruction, outputFormat))
        {
            var formatIndex = OutputFormatRegex.Match(instruction).Index;
            candidates.Add((formatIndex >= 0 ? formatIndex : instruction.Length, new IntentGoal
            {
                Kind = IntentGoalKinds.ConvertFormat,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["format"] = outputFormat
                }
            }));
        }

        if (advancedGoal is not null)
        {
            candidates.Add((instruction.Length, advancedGoal));
        }

        if (!candidates.Any(candidate => string.Equals(candidate.Goal.Kind, IntentGoalKinds.CropFrame, StringComparison.OrdinalIgnoreCase)) &&
            ShouldInferVerticalCropGoal(instruction, preset, mentionedPlatforms, hasVerticalCue, hasShortFormCue))
        {
            candidates.Add((FindVerticalCueIndex(instruction), new IntentGoal
            {
                Kind = IntentGoalKinds.CropFrame,
                Parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
                {
                    ["aspect_ratio"] = string.IsNullOrWhiteSpace(aspectRatio) ? "9:16" : aspectRatio
                }
            }));
        }

        return candidates
            .OrderBy(candidate => candidate.Index)
            .Select(candidate => candidate.Goal)
            .GroupBy(goal => goal.Kind, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .ToArray();
    }

    public static IReadOnlyList<IntentConstraint> DetectConstraints(string instruction)
    {
        var constraints = new List<IntentConstraint>();
        var outputFormat = ExtractOutputFormat(instruction);
        var preset = DetectPreset(instruction);
        var aspectRatio = ExtractAspectRatio(instruction);

        if (string.IsNullOrWhiteSpace(aspectRatio) &&
            HasReframeSignal(instruction))
        {
            aspectRatio = "9:16";
        }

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

        if (!string.IsNullOrWhiteSpace(aspectRatio))
        {
            constraints.Add(new IntentConstraint
            {
                Kind = IntentConstraintKinds.AspectRatio,
                Value = aspectRatio
            });
        }

        return constraints;
    }

    public static IReadOnlyList<IntentPreference> DetectPreferences(string instruction)
    {
        var preferences = new List<IntentPreference>();
        var quality = DetectQualityPreference(instruction);
        var cropSafety = DetectCropSafetyPreference(instruction);
        var flexibility = DetectFlexibilityPreference(instruction);

        if (!string.IsNullOrWhiteSpace(quality))
        {
            preferences.Add(new IntentPreference
            {
                Kind = IntentPreferenceKinds.Quality,
                Value = quality
            });
        }

        if (!string.IsNullOrWhiteSpace(cropSafety))
        {
            preferences.Add(new IntentPreference
            {
                Kind = IntentPreferenceKinds.CropSafety,
                Value = cropSafety
            });
        }

        if (!string.IsNullOrWhiteSpace(flexibility))
        {
            preferences.Add(new IntentPreference
            {
                Kind = IntentPreferenceKinds.Flexibility,
                Value = flexibility
            });
        }

        return preferences;
    }

    private static bool ShouldReduceSize(string instruction)
    {
        return ReduceSizeCueRegex.IsMatch(instruction) ||
               WhatsappRegex.IsMatch(instruction) ||
               DiscordRegex.IsMatch(instruction);
    }

    private static bool ShouldConvertFormat(string instruction, string? outputFormat)
    {
        if (string.IsNullOrWhiteSpace(outputFormat))
        {
            return false;
        }

        var explicitVerb = Regex.IsMatch(
            instruction,
            "\\b(?:convert|transcode|converta|converter|converte)\\b",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        return explicitVerb ||
               ExtractAudioCueRegex.IsMatch(instruction) ||
               GifCueRegex.IsMatch(instruction) ||
               Regex.IsMatch(instruction, "\\b(?:to|into|para|em)\\s+" + Regex.Escape(outputFormat) + "\\b",
                   RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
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

    public static bool TryExtractImplicitTrimGoal(string instruction, out IntentGoal? goal)
    {
        return TryExtractImplicitTrimGoalInternal(instruction, out _, out goal);
    }

    private static bool TryExtractImplicitTrimGoalInternal(string instruction, out int index, out IntentGoal? goal)
    {
        foreach (var regex in EnumerateImplicitTrimRegexes())
        {
            var match = regex.Match(instruction);

            if (!match.Success)
            {
                continue;
            }

            index = match.Index;
            goal = BuildImplicitTrimGoal(match);
            return true;
        }

        index = -1;
        goal = null;
        return false;
    }

    private static IEnumerable<Regex> EnumerateImplicitTrimRegexes()
    {
        yield return ImplicitLeadingTrimRegex;
        yield return FirstDurationTrimRegex;
        yield return ShortenToDurationRegex;
    }

    private static IntentGoal BuildImplicitTrimGoal(Match match)
    {
        var approximate = match.Groups["approx"].Success && !string.IsNullOrWhiteSpace(match.Groups["approx"].Value);
        var duration = match.Groups["duration"].Value;
        var parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
        {
            ["start"] = "0",
            ["end"] = duration
        };

        if (approximate)
        {
            parameters["approximate"] = "true";
            parameters["tolerance_seconds"] = DefaultApproximateTrimToleranceSeconds;
        }

        return new IntentGoal
        {
            Kind = IntentGoalKinds.TrimTime,
            Parameters = parameters
        };
    }

    private static bool HasVerticalOrientationCue(string instruction)
    {
        return SocialVerticalCueRegex.IsMatch(instruction);
    }

    private static bool HasShortFormCue(string instruction)
    {
        return ShortFormCueRegex.IsMatch(instruction);
    }

    private static bool HasShortFormContext(string instruction)
    {
        return HasVerticalOrientationCue(instruction) || HasShortFormCue(instruction);
    }

    private static bool HasAdvancedDirective(string instruction)
    {
        return AdvancedDirectiveRegexes.Any(regex => regex.IsMatch(instruction));
    }

    private static IntentGoal? TryBuildAdvancedFfmpegGoal(string instruction)
    {
        var ffmpegArgs = ExtractDirectiveValue(instruction, FfmpegArgsDirectiveRegex);
        var globalOptions = ExtractDirectiveValue(instruction, GlobalOptionsDirectiveRegex);
        var videoFilter = ExtractDirectiveValue(instruction, VideoFilterDirectiveRegex);
        var audioFilter = ExtractDirectiveValue(instruction, AudioFilterDirectiveRegex);
        var filterComplex = ExtractDirectiveValue(instruction, FilterComplexDirectiveRegex);

        if (string.IsNullOrWhiteSpace(ffmpegArgs) &&
            string.IsNullOrWhiteSpace(globalOptions) &&
            string.IsNullOrWhiteSpace(videoFilter) &&
            string.IsNullOrWhiteSpace(audioFilter) &&
            string.IsNullOrWhiteSpace(filterComplex))
        {
            return null;
        }

        var parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        AddParameterIfPresent(parameters, "ffmpeg_args", ffmpegArgs);
        AddParameterIfPresent(parameters, "global_options", globalOptions);
        AddParameterIfPresent(parameters, "video_filter", videoFilter);
        AddParameterIfPresent(parameters, "audio_filter", audioFilter);
        AddParameterIfPresent(parameters, "filter_complex", filterComplex);

        return new IntentGoal
        {
            Kind = IntentGoalKinds.AdvancedFfmpeg,
            Parameters = parameters
        };
    }

    private static Regex BuildDirectiveRegex(params string[] markers)
    {
        return new Regex(
            $"(?:{string.Join("|", markers)})\\s*[:=]\\s*",
            RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);
    }

    private static string? ExtractDirectiveValue(string instruction, Regex markerRegex)
    {
        var match = markerRegex.Match(instruction);

        if (!match.Success)
        {
            return null;
        }

        var valueStart = match.Index + match.Length;
        var valueEnd = instruction.Length;

        foreach (var regex in AdvancedDirectiveRegexes)
        {
            var next = regex.Match(instruction, valueStart);

            if (next.Success && next.Index < valueEnd)
            {
                valueEnd = next.Index;
            }
        }

        var value = instruction[valueStart..valueEnd].Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value.TrimEnd(',', ';');
    }

    private static void AddParameterIfPresent(IDictionary<string, string?> parameters, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            parameters[key] = value;
        }
    }

    private static string? NormalizeLanguageCode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        return value.Trim().ToLowerInvariant() switch
        {
            "portuguese" or "português" or "pt-br" => "por",
            "english" or "inglês" or "ingles" => "eng",
            "spanish" or "espanhol" => "spa",
            "french" or "francês" or "frances" => "fra",
            "german" or "alemão" or "alemao" => "deu",
            "japanese" or "japonês" or "japones" => "jpn",
            _ => null
        };
    }

    private static bool ShouldInferSocialReframeGoal(
        string? preset,
        IReadOnlyList<string> mentionedPlatforms,
        bool hasVerticalCue,
        bool hasShortFormCue)
    {
        if (!string.IsNullOrWhiteSpace(preset) &&
            preset is SocialPresetNames.TikTok or SocialPresetNames.InstagramReels or SocialPresetNames.YoutubeShorts)
        {
            return true;
        }

        if (mentionedPlatforms.Count > 1)
        {
            return true;
        }

        return hasShortFormCue || (hasVerticalCue && mentionedPlatforms.Count > 0);
    }

    private static bool ShouldInferVerticalCropGoal(
        string instruction,
        string? preset,
        IReadOnlyList<string> mentionedPlatforms,
        bool hasVerticalCue,
        bool hasShortFormCue)
    {
        return (hasVerticalCue || string.Equals(ExtractAspectRatio(instruction), "9:16", StringComparison.OrdinalIgnoreCase)) &&
               string.IsNullOrWhiteSpace(preset) &&
               mentionedPlatforms.Count == 0 &&
               !hasShortFormCue;
    }

    private static IntentGoal BuildSocialReframeGoal(
        string? preset,
        IReadOnlyList<string> mentionedPlatforms,
        string? aspectRatio,
        bool hasVerticalCue,
        bool hasShortFormCue)
    {
        var parameters = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        if (!string.IsNullOrWhiteSpace(preset))
        {
            parameters["platform"] = preset;
        }

        if (hasVerticalCue || hasShortFormCue || string.Equals(aspectRatio, "9:16", StringComparison.OrdinalIgnoreCase))
        {
            parameters["orientation"] = "vertical";
        }

        if (string.IsNullOrWhiteSpace(preset) && mentionedPlatforms.Count > 0)
        {
            parameters["platform_candidates"] = SocialPlatformAliasResolver.SerializeCandidates(mentionedPlatforms);
        }

        return new IntentGoal
        {
            Kind = IntentGoalKinds.ReframeSocial,
            Parameters = parameters
        };
    }

    private static int FindSocialCueIndex(string instruction, string? preset, IReadOnlyList<string> mentionedPlatforms)
    {
        foreach (var candidate in mentionedPlatforms)
        {
            var displayName = SocialPlatformAliasResolver.GetDisplayName(candidate);
            var index = instruction.IndexOf(displayName, StringComparison.OrdinalIgnoreCase);

            if (index >= 0)
            {
                return index;
            }
        }

        if (!string.IsNullOrWhiteSpace(preset))
        {
            var presetIndex = instruction.IndexOf(preset, StringComparison.OrdinalIgnoreCase);

            if (presetIndex >= 0)
            {
                return presetIndex;
            }
        }

        return FindVerticalCueIndex(instruction);
    }

    private static int FindVerticalCueIndex(string instruction)
    {
        var match = SocialVerticalCueRegex.Match(instruction);
        return match.Success ? match.Index : 0;
    }
}
