using Vexor.Cli;

namespace Vexor.Tests;

public sealed class CliArgumentParserTests
{
    [Fact]
    public void Parse_WithoutInstruction_EntersShellMode()
    {
        var result = CliArgumentParser.Parse([]);

        Assert.True(result.IsValid);
        Assert.NotNull(result.Value);
        Assert.True(result.Value!.LaunchShell);
        Assert.Equal(string.Empty, result.Value.Instruction);
    }

    [Fact]
    public void Parse_WithInstruction_UsesDirectMode()
    {
        var result = CliArgumentParser.Parse(["make", "video.mp4", "smaller", "--dry-run"]);

        Assert.True(result.IsValid);
        Assert.NotNull(result.Value);
        Assert.False(result.Value!.LaunchShell);
        Assert.Equal("make video.mp4 smaller", result.Value.Instruction);
        Assert.True(result.Value.DryRun);
    }

    [Fact]
    public void Parse_WithHelp_SetsShowHelp()
    {
        var result = CliArgumentParser.Parse(["--help"]);

        Assert.True(result.IsValid);
        Assert.NotNull(result.Value);
        Assert.True(result.Value!.ShowHelp);
    }
}
