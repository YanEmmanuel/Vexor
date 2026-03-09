namespace Vexor.Models;

public sealed class BuiltCommand
{
    public string FileName { get; init; } = string.Empty;

    public IReadOnlyList<string> Arguments { get; init; } = Array.Empty<string>();

    public string DisplayCommand { get; init; } = string.Empty;
}
