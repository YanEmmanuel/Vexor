namespace Vexor.Models;

public sealed class CommandExecutionResult
{
    public bool Success => ExitCode == 0 && string.IsNullOrWhiteSpace(ErrorMessage);

    public int ExitCode { get; init; }

    public string StandardOutput { get; init; } = string.Empty;

    public string StandardError { get; init; } = string.Empty;

    public string? ErrorMessage { get; init; }
}
