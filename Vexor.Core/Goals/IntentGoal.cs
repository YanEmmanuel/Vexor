using System.Text.Json.Serialization;

namespace Vexor.Domain.Intent;

public sealed class IntentGoal
{
    [JsonPropertyName("kind")]
    public string? Kind { get; init; }

    [JsonPropertyName("parameters")]
    public Dictionary<string, string?> Parameters { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public string? Get(string key)
    {
        return Parameters.TryGetValue(key, out var value) ? value : null;
    }
}
