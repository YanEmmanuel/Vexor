using System.Text.Json.Serialization;

namespace Vexor.Domain.Intent;

public sealed class OutputTarget
{
    [JsonPropertyName("path")]
    public string? Path { get; init; }

    [JsonPropertyName("containerFormat")]
    public string? ContainerFormat { get; init; }

    [JsonPropertyName("videoCodec")]
    public string? VideoCodec { get; init; }

    [JsonPropertyName("audioCodec")]
    public string? AudioCodec { get; init; }

    [JsonPropertyName("preset")]
    public string? Preset { get; init; }
}
