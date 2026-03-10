using Vexor.Domain.Intent;
using Vexor.Validation;

namespace Vexor.Tests;

public sealed class MediaIntentValidatorTests
{
    private readonly MediaIntentValidator _validator = new();

    [Fact]
    public void Validate_NormalizesSemanticIntentFields()
    {
        var result = _validator.Validate(new MediaIntent
        {
            InputPath = " \"Video.MP4\" ",
            Goals =
            [
                new IntentGoal
                {
                    Kind = " TRIM_TIME ",
                    Parameters = new Dictionary<string, string?>
                    {
                        ["START"] = "00:10",
                        ["END"] = "00:25"
                    }
                }
            ],
            Constraints =
            [
                new IntentConstraint
                {
                    Kind = " COMPATIBILITY ",
                    Value = " TIKTOK "
                }
            ]
        });

        Assert.True(result.IsValid);
        Assert.Equal("Video.MP4", result.Value!.InputPath);
        Assert.Equal(IntentGoalKinds.TrimTime, result.Value.Goals[0].Kind);
        Assert.Equal(SocialPresetNames.TikTok, result.Value.Constraints[0].Value);
    }

    [Fact]
    public void Validate_FailsWithoutGoals()
    {
        var result = _validator.Validate(new MediaIntent
        {
            InputPath = "video.mp4"
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("At least one intent goal", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_RejectsUnsupportedCompatibilityPreset()
    {
        var result = _validator.Validate(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ],
            Constraints =
            [
                new IntentConstraint
                {
                    Kind = IntentConstraintKinds.Compatibility,
                    Value = "messenger_pigeon"
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("Unsupported compatibility preset", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_ConcatRequiresTwoInputs()
    {
        var result = _validator.Validate(new MediaIntent
        {
            InputPath = "one.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ConcatClips
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("at least two input files", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_NormalizesSocialPlatformAliases()
    {
        var result = _validator.Validate(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReframeSocial,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["platform"] = "reels"
                    }
                }
            ],
            Constraints =
            [
                new IntentConstraint
                {
                    Kind = IntentConstraintKinds.Compatibility,
                    Value = "reels"
                }
            ],
            Output = new OutputTarget
            {
                Preset = "reels"
            }
        });

        Assert.True(result.IsValid);
        Assert.Equal(SocialPresetNames.InstagramReels, result.Value!.Goals[0].Get("platform"));
        Assert.Equal(SocialPresetNames.InstagramReels, result.Value.Constraints[0].Value);
        Assert.Equal(SocialPresetNames.InstagramReels, result.Value.Output.Preset);
    }

    [Fact]
    public void Validate_AdvancedFfmpegRequiresExplicitOptions()
    {
        var result = _validator.Validate(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.AdvancedFfmpeg
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("advanced_ffmpeg requires", StringComparison.Ordinal));
    }

    [Fact]
    public void Validate_RejectsUnsupportedColorFilterStyle()
    {
        var result = _validator.Validate(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ApplyColorFilter,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["style"] = "alien_ocean"
                    }
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("apply_color_filter style", StringComparison.Ordinal));
    }
}
