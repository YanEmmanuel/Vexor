using Vexor.Execution;
using Vexor.Models;
using Vexor.Tests.TestDoubles;

namespace Vexor.Tests;

public sealed class CommandExecutorTests
{
    [Fact]
    public async Task ExecuteAsync_ReportsProgressFromFfmpegStderr()
    {
        var processRunner = new StubProcessRunner(
            new ProcessRunResult
            {
                ExitCode = 0,
                StandardError = "done"
            },
            ["frame= 150 fps=0.0 q=0.0 size=0kB time=00:00:05.00 bitrate=0.0kbits/s speed=1x"]);
        var executor = new CommandExecutor(processRunner);
        var updates = new List<CommandProgressUpdate>();
        var progress = new Progress<CommandProgressUpdate>(update => updates.Add(update));

        var result = await executor.ExecuteAsync(
            new BuiltCommand
            {
                FileName = "ffmpeg",
                Arguments = ["-i", "video.mp4", "output.mp4"]
            },
            TimeSpan.FromSeconds(10),
            progress);

        Assert.True(result.Success);
        Assert.Single(updates);
        Assert.NotNull(updates[0].Percentage);
        Assert.Equal(50d, updates[0].Percentage!.Value, 3);
        Assert.Equal(TimeSpan.FromSeconds(5), updates[0].ProcessedDuration);
    }
}
