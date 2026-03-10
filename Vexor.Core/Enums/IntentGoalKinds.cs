namespace Vexor.Domain.Intent;

public static class IntentGoalKinds
{
    public const string ConvertFormat = "convert_format";
    public const string ExtractAudio = "extract_audio";
    public const string TrimTime = "trim_time";
    public const string CropFrame = "crop_frame";
    public const string Resize = "resize";
    public const string ReframeSocial = "reframe_social";
    public const string ReduceSize = "reduce_size";
    public const string MuteAudio = "mute_audio";
    public const string CreateGif = "create_gif";
    public const string GenerateThumbnail = "generate_thumbnail";
    public const string ConcatClips = "concat_clips";
    public const string BurnSubtitles = "burn_subtitles";
    public const string AttachSubtitles = "attach_subtitles";
    public const string AddSubtitles = "add_subtitles";
    public const string ApplyColorFilter = "apply_color_filter";
    public const string AdvancedFfmpeg = "advanced_ffmpeg";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        ConvertFormat,
        ExtractAudio,
        TrimTime,
        CropFrame,
        Resize,
        ReframeSocial,
        ReduceSize,
        MuteAudio,
        CreateGif,
        GenerateThumbnail,
        ConcatClips,
        BurnSubtitles,
        AttachSubtitles,
        AddSubtitles,
        ApplyColorFilter,
        AdvancedFfmpeg
    };
}
