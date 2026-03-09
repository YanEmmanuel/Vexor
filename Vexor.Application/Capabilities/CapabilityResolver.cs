using Vexor.Abstractions;
using Vexor.Domain.Intent;
using Vexor.Domain.Media;
using Vexor.Validation;

namespace Vexor.Planning;

public sealed class CapabilityResolver : ICapabilityResolver
{
    public ValidationResult<MediaProfile> Resolve(MediaIntent intent, MediaProbeResult? probeResult)
    {
        if (probeResult is null)
        {
            if (string.IsNullOrWhiteSpace(intent.InputPath))
            {
                return ValidationResult<MediaProfile>.Success(new MediaProfile());
            }

            return ValidationResult<MediaProfile>.Success(new MediaProfile
            {
                InputPath = intent.InputPath
            });
        }

        var videoStream = probeResult.Streams.FirstOrDefault(stream =>
            string.Equals(stream.CodecType, "video", StringComparison.OrdinalIgnoreCase));
        var audioStream = probeResult.Streams.FirstOrDefault(stream =>
            string.Equals(stream.CodecType, "audio", StringComparison.OrdinalIgnoreCase));

        var aspectRatio = videoStream?.DisplayAspectRatio;

        if (string.IsNullOrWhiteSpace(aspectRatio) &&
            videoStream?.Width is > 0 &&
            videoStream.Height is > 0)
        {
            var gcd = GreatestCommonDivisor(videoStream.Width.Value, videoStream.Height.Value);
            aspectRatio = $"{videoStream.Width / gcd}:{videoStream.Height / gcd}";
        }

        return ValidationResult<MediaProfile>.Success(new MediaProfile
        {
            InputPath = probeResult.InputPath,
            ContainerFormat = probeResult.ContainerFormat,
            Duration = probeResult.Duration,
            Bitrate = probeResult.Bitrate,
            FileSizeBytes = probeResult.FileSizeBytes,
            HasVideo = videoStream is not null,
            HasAudio = audioStream is not null,
            Width = videoStream?.Width,
            Height = videoStream?.Height,
            AspectRatio = aspectRatio,
            FrameRate = videoStream?.FrameRate,
            VideoCodec = videoStream?.CodecName,
            AudioCodec = audioStream?.CodecName
        });
    }

    private static int GreatestCommonDivisor(int left, int right)
    {
        while (right != 0)
        {
            (left, right) = (right, left % right);
        }

        return Math.Abs(left);
    }
}
