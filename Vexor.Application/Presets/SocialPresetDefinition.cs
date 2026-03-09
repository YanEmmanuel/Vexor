namespace Vexor.Planning.Presets;

public sealed class SocialPresetDefinition
{
    public string Name { get; init; } = string.Empty;

    public int? TargetWidth { get; init; }

    public int? TargetHeight { get; init; }

    public string? AspectRatio { get; init; }

    public string ContainerFormat { get; init; } = "mp4";

    public string VideoCodec { get; init; } = "libx264";

    public string AudioCodec { get; init; } = "aac";

    public string VideoPreset { get; init; } = "medium";

    public string Crf { get; init; } = "23";

    public string AudioBitrate { get; init; } = "128k";
}
