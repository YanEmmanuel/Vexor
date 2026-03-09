namespace Vexor.Domain.Media;

public sealed class MediaStreamInfo
{
    public int Index { get; init; }

    public string? CodecType { get; init; }

    public string? CodecName { get; init; }

    public int? Width { get; init; }

    public int? Height { get; init; }

    public TimeSpan? Duration { get; init; }

    public long? Bitrate { get; init; }

    public double? FrameRate { get; init; }

    public int? Channels { get; init; }

    public int? SampleRate { get; init; }

    public string? DisplayAspectRatio { get; init; }

    public int? Rotation { get; init; }
}
