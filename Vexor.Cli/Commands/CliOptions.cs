namespace Vexor.Cli;

public sealed class CliOptions
{
    public string Instruction { get; init; } = string.Empty;

    public bool LaunchShell { get; init; }

    public bool DryRun { get; init; }

    public bool Yes { get; init; }

    public bool NonInteractive { get; init; }

    public bool ShowHelp { get; init; }
}
