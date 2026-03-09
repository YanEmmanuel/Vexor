namespace Vexor.Domain.Media;

public sealed class MediaProfile
{
    public string InputPath { get; init; } = string.Empty;

    public string? ContainerFormat { get; init; }

    public TimeSpan? Duration { get; init; }

    public long? Bitrate { get; init; }

    public long? FileSizeBytes { get; init; }

    public bool HasVideo { get; init; }

    public bool HasAudio { get; init; }

    public int? Width { get; init; }

    public int? Height { get; init; }

    public string? AspectRatio { get; init; }

    public double? FrameRate { get; init; }

    public string? VideoCodec { get; init; }

    public string? AudioCodec { get; init; }
}
