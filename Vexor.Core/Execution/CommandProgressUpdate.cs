namespace Vexor.Models;

public sealed class CommandProgressUpdate
{
    public double? Percentage { get; init; }

    public TimeSpan? ProcessedDuration { get; init; }

    public string? StatusText { get; init; }
}
