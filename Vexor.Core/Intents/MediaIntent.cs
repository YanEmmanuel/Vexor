using System.Text.Json.Serialization;

namespace Vexor.Domain.Intent;

public sealed class MediaIntent
{
    [JsonPropertyName("inputPath")]
    public string? InputPath { get; init; }

    [JsonPropertyName("inputPaths")]
    public IReadOnlyList<string> InputPaths { get; init; } = Array.Empty<string>();

    [JsonPropertyName("goals")]
    public IReadOnlyList<IntentGoal> Goals { get; init; } = Array.Empty<IntentGoal>();

    [JsonPropertyName("constraints")]
    public IReadOnlyList<IntentConstraint> Constraints { get; init; } = Array.Empty<IntentConstraint>();

    [JsonPropertyName("preferences")]
    public IReadOnlyList<IntentPreference> Preferences { get; init; } = Array.Empty<IntentPreference>();

    [JsonPropertyName("output")]
    public OutputTarget Output { get; init; } = new();

    public IReadOnlyList<string> GetAllInputPaths()
    {
        if (string.IsNullOrWhiteSpace(InputPath))
        {
            return InputPaths;
        }

        if (InputPaths.Count == 0)
        {
            return [InputPath];
        }

        return [InputPath, .. InputPaths];
    }
}
