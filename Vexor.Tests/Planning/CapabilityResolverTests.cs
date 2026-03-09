using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.Planning;

namespace Vexor.Tests;

public sealed class CapabilityResolverTests
{
    [Fact]
    public void Resolve_MapsProbeResultIntoMediaProfile()
    {
        var resolver = new CapabilityResolver();
        var probeResult = new MediaProbeResult
        {
            InputPath = "video.mp4",
            ContainerFormat = "mp4",
            Duration = TimeSpan.FromSeconds(90),
            Bitrate = 1_500_000,
            FileSizeBytes = 12_000_000,
            Streams =
            [
                new MediaStreamInfo
                {
                    Index = 0,
                    CodecType = "video",
                    CodecName = "h264",
                    Width = 1920,
                    Height = 1080,
                    DisplayAspectRatio = "16:9",
                    FrameRate = 30
                },
                new MediaStreamInfo
                {
                    Index = 1,
                    CodecType = "audio",
                    CodecName = "aac"
                }
            ]
        };

        var result = resolver.Resolve(new MediaIntent { InputPath = "video.mp4" }, probeResult);

        Assert.True(result.IsValid);
        Assert.True(result.Value!.HasVideo);
        Assert.True(result.Value.HasAudio);
        Assert.Equal("16:9", result.Value.AspectRatio);
        Assert.Equal(1920, result.Value.Width);
        Assert.Equal("h264", result.Value.VideoCodec);
    }
}
