using Vexor.Domain.Intent;
using Vexor.Validation;

namespace Vexor.Tests;

public sealed class ExecutionReadinessValidationTests
{
    private readonly MediaIntentValidator _validator = new();

    [Fact]
    public void ValidateExecutionReadiness_RejectsMissingInputPath()
    {
        var result = _validator.ValidateExecutionReadiness(new MediaIntent
        {
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReframeSocial,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["platform"] = SocialPresetNames.TikTok
                    }
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("input media path", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidateExecutionReadiness_RejectsPartialSocialIntentWithoutResolvedPlatform()
    {
        var result = _validator.ValidateExecutionReadiness(new MediaIntent
        {
            InputPath = "/tmp/video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReframeSocial,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["orientation"] = "vertical",
                        ["platform_candidates"] = $"{SocialPresetNames.TikTok}|{SocialPresetNames.InstagramReels}"
                    }
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("supported platform preset", StringComparison.Ordinal));
    }

    [Fact]
    public void ValidateExecutionReadiness_AcceptsExplicitSocialPresetWhenEverythingNeededIsPresent()
    {
        var result = _validator.ValidateExecutionReadiness(new MediaIntent
        {
            InputPath = "/tmp/video.mp4",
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
            ]
        });

        Assert.True(result.IsValid);
        var socialGoal = Assert.Single(result.Value!.Goals);
        Assert.Equal(SocialPresetNames.InstagramReels, socialGoal.Get("platform"));
    }
}
