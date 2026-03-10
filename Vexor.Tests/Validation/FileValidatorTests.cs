using Vexor.Domain.Intent;
using Vexor.Tests.TestDoubles;
using Vexor.Validation;

namespace Vexor.Tests;

public sealed class FileValidatorTests
{
    [Fact]
    public void Validate_NormalizesTrimGoalTimestamps()
    {
        var validator = new FileValidator(new FakeFileSystem("video.mp4"));

        var result = validator.Validate(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.TrimTime,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["start"] = "00:10",
                        ["end"] = "00:25"
                    }
                }
            ]
        });

        Assert.True(result.IsValid);
        Assert.Equal("00:00:10", result.Value!.Goals[0].Get("start"));
        Assert.Equal("00:00:25", result.Value.Goals[0].Get("end"));
    }

    [Fact]
    public void Validate_FailsWhenInputFileIsMissing()
    {
        var validator = new FileValidator(new FakeFileSystem());

        var result = validator.Validate(new MediaIntent
        {
            InputPath = "missing.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("does not exist", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_NormalizesTrimGoalProvidedAsPlainSeconds()
    {
        var validator = new FileValidator(new FakeFileSystem("video.mp4"));

        var result = validator.Validate(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.TrimTime,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["start"] = "0",
                        ["end"] = "20",
                        ["approximate"] = "true"
                    }
                }
            ]
        });

        Assert.True(result.IsValid);
        Assert.Equal("00:00:00", result.Value!.Goals[0].Get("start"));
        Assert.Equal("00:00:20", result.Value.Goals[0].Get("end"));
        Assert.Equal("true", result.Value.Goals[0].Get("approximate"));
    }

    [Fact]
    public void Validate_RejectsMissingSubtitleFile()
    {
        var validator = new FileValidator(new FakeFileSystem("video.mp4"));

        var result = validator.Validate(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.BurnSubtitles,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["subtitle_file"] = "captions.srt"
                    }
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("subtitle file", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_RejectsMissingAttachedSubtitleFile()
    {
        var validator = new FileValidator(new FakeFileSystem("video.mp4"));

        var result = validator.Validate(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.AttachSubtitles,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["subtitle_file"] = "captions.srt"
                    }
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains(IntentGoalKinds.AttachSubtitles, StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_RejectsMissingSemanticSubtitleFile()
    {
        var validator = new FileValidator(new FakeFileSystem("video.mp4"));

        var result = validator.Validate(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.AddSubtitles,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["subtitle_file"] = "captions.srt"
                    }
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains(IntentGoalKinds.AddSubtitles, StringComparison.Ordinal));
    }
}
