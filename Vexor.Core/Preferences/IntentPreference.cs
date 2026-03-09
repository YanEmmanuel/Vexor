using System.Text.Json.Serialization;

namespace Vexor.Domain.Intent;

public sealed class IntentPreference
{
    [JsonPropertyName("kind")]
    public string? Kind { get; init; }

    [JsonPropertyName("value")]
    public string? Value { get; init; }

    [JsonPropertyName("parameters")]
    public Dictionary<string, string?> Parameters { get; init; } = new(StringComparer.OrdinalIgnoreCase);
}
