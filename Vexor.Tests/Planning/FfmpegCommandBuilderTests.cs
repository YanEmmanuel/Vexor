using Vexor.Domain.Intent;
using Vexor.Domain.Planning;
using Vexor.Planning;

namespace Vexor.Tests;

public sealed class FfmpegCommandBuilderTests
{
    private readonly FfmpegCommandBuilder _builder = new();

    [Fact]
    public void Build_HandlesMultipleInputsAndFilterComplex()
    {
        var plan = new ExecutionPlan
        {
            Inputs =
            [
                new ExecutionInput { Path = "clips/one.mp4" },
                new ExecutionInput { Path = "clips/two.mp4" }
            ],
            FilterComplex = "[0:v:0][0:a:0][1:v:0][1:a:0]concat=n=2:v=1:a=1[v][a]",
            MapOptions = ["-map", "[v]", "-map", "[a]"],
            CodecOptions = ["-c:v", "libx264", "-c:a", "aac"],
            Output = new OutputTarget
            {
                Path = "exports/final cut.mp4",
                ContainerFormat = "mp4"
            }
        };

        var built = _builder.Build(plan);

        Assert.Equal("ffmpeg", built.FileName);
        Assert.Equal(
            ["-i", "clips/one.mp4", "-i", "clips/two.mp4", "-filter_complex", "[0:v:0][0:a:0][1:v:0][1:a:0]concat=n=2:v=1:a=1[v][a]", "-map", "[v]", "-map", "[a]", "-c:v", "libx264", "-c:a", "aac", "exports/final cut.mp4"],
            built.Arguments);
        Assert.Contains("\"exports/final cut.mp4\"", built.DisplayCommand);
    }
}
