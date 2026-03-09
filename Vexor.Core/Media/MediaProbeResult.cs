namespace Vexor.Domain.Media;

public sealed class MediaProbeResult
{
    public string InputPath { get; init; } = string.Empty;

    public string? ContainerFormat { get; init; }

    public TimeSpan? Duration { get; init; }

    public long? Bitrate { get; init; }

    public long? FileSizeBytes { get; init; }

    public IReadOnlyList<MediaStreamInfo> Streams { get; init; } = Array.Empty<MediaStreamInfo>();
}
