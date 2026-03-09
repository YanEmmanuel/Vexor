using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Vexor.Abstractions;
using Vexor.Domain.Media;
using Vexor.Validation;

namespace Vexor.Execution;

public sealed class FfprobeMediaProbe : IMediaProbe
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IProcessRunner _processRunner;

    public FfprobeMediaProbe(IProcessRunner processRunner)
    {
        _processRunner = processRunner;
    }

    public async Task<ValidationResult<MediaProbeResult>> ProbeAsync(
        string inputFile,
        CancellationToken cancellationToken = default)
    {
        var result = await _processRunner.RunAsync(
            "ffprobe",
            [
                "-v", "error",
                "-print_format", "json",
                "-show_format",
                "-show_streams",
                inputFile
            ],
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            if (!string.IsNullOrWhiteSpace(result.ErrorMessage))
            {
                return ValidationResult<MediaProbeResult>.Failure(result.ErrorMessage);
            }

            var stderr = string.IsNullOrWhiteSpace(result.StandardError)
                ? "Unable to inspect media with ffprobe."
                : result.StandardError.Trim();

            return ValidationResult<MediaProbeResult>.Failure(stderr);
        }

        FfprobeResponse? payload;

        try
        {
            payload = JsonSerializer.Deserialize<FfprobeResponse>(result.StandardOutput, JsonOptions);
        }
        catch (JsonException)
        {
            return ValidationResult<MediaProbeResult>.Failure("ffprobe returned invalid JSON.");
        }

        if (payload?.Format is null)
        {
            return ValidationResult<MediaProbeResult>.Failure("ffprobe did not return media format information.");
        }

        var streams = payload.Streams?.Select(MapStream).ToArray() ?? [];

        return ValidationResult<MediaProbeResult>.Success(new MediaProbeResult
        {
            InputPath = inputFile,
            ContainerFormat = payload.Format.FormatName?.Split(',').FirstOrDefault(),
            Duration = TryParseSeconds(payload.Format.Duration),
            Bitrate = TryParseLong(payload.Format.BitRate),
            FileSizeBytes = TryParseLong(payload.Format.Size),
            Streams = streams
        });
    }

    private static MediaStreamInfo MapStream(FfprobeStream source)
    {
        int? rotation = null;

        if (source.Tags is not null &&
            source.Tags.TryGetValue("rotate", out var rotateValue) &&
            int.TryParse(rotateValue, out var parsedRotation))
        {
            rotation = parsedRotation;
        }

        return new MediaStreamInfo
        {
            Index = source.Index,
            CodecType = source.CodecType,
            CodecName = source.CodecName,
            Width = source.Width,
            Height = source.Height,
            Duration = TryParseSeconds(source.Duration),
            Bitrate = TryParseLong(source.BitRate),
            FrameRate = TryParseFrameRate(source.AverageFrameRate),
            Channels = source.Channels,
            SampleRate = TryParseInt(source.SampleRate),
            DisplayAspectRatio = source.DisplayAspectRatio,
            Rotation = rotation
        };
    }

    private static TimeSpan? TryParseSeconds(string? value)
    {
        if (!double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) || seconds <= 0)
        {
            return null;
        }

        return TimeSpan.FromSeconds(seconds);
    }

    private static long? TryParseLong(string? value)
    {
        return long.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    private static int? TryParseInt(string? value)
    {
        return int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number)
            ? number
            : null;
    }

    private static double? TryParseFrameRate(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var parts = value.Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length == 2 &&
            double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var numerator) &&
            double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var denominator) &&
            denominator > 0)
        {
            return numerator / denominator;
        }

        return double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : null;
    }

    private sealed class FfprobeResponse
    {
        [JsonPropertyName("format")]
        public FfprobeFormat? Format { get; init; }

        [JsonPropertyName("streams")]
        public IReadOnlyList<FfprobeStream>? Streams { get; init; }
    }

    private sealed class FfprobeFormat
    {
        [JsonPropertyName("format_name")]
        public string? FormatName { get; init; }

        [JsonPropertyName("duration")]
        public string? Duration { get; init; }

        [JsonPropertyName("bit_rate")]
        public string? BitRate { get; init; }

        [JsonPropertyName("size")]
        public string? Size { get; init; }
    }

    private sealed class FfprobeStream
    {
        [JsonPropertyName("index")]
        public int Index { get; init; }

        [JsonPropertyName("codec_type")]
        public string? CodecType { get; init; }

        [JsonPropertyName("codec_name")]
        public string? CodecName { get; init; }

        [JsonPropertyName("width")]
        public int? Width { get; init; }

        [JsonPropertyName("height")]
        public int? Height { get; init; }

        [JsonPropertyName("duration")]
        public string? Duration { get; init; }

        [JsonPropertyName("bit_rate")]
        public string? BitRate { get; init; }

        [JsonPropertyName("avg_frame_rate")]
        public string? AverageFrameRate { get; init; }

        [JsonPropertyName("channels")]
        public int? Channels { get; init; }

        [JsonPropertyName("sample_rate")]
        public string? SampleRate { get; init; }

        [JsonPropertyName("display_aspect_ratio")]
        public string? DisplayAspectRatio { get; init; }

        [JsonPropertyName("tags")]
        public Dictionary<string, string>? Tags { get; init; }
    }
}
