using Vexor.Domain.Intent;
using Vexor.Validation;

namespace Vexor.Tests;

public sealed class SemanticViabilityValidationTests
{
    private readonly MediaIntentValidator _validator = new();

    [Fact]
    public void ValidateSemanticViability_AcceptsPartialSocialIntentWithoutInputPath()
    {
        var result = _validator.ValidateSemanticViability(new MediaIntent
        {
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
            ],
            Constraints =
            [
                new IntentConstraint
                {
                    Kind = IntentConstraintKinds.AspectRatio,
                    Value = "9:16"
                }
            ]
        });

        Assert.True(result.IsValid);
        Assert.Null(result.Value!.InputPath);
    }

    [Fact]
    public void ValidateSemanticViability_AcceptsVerticalCropIntentWithoutInputPath()
    {
        var result = _validator.ValidateSemanticViability(new MediaIntent
        {
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.CropFrame,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["aspect_ratio"] = "9:16"
                    }
                }
            ]
        });

        Assert.True(result.IsValid);
    }

    [Fact]
    public void ValidateSemanticViability_RejectsSocialGoalWithoutPlatformOrPartialSignals()
    {
        var result = _validator.ValidateSemanticViability(new MediaIntent
        {
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReframeSocial
                }
            ]
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, error => error.Contains("partial social-video cues", StringComparison.Ordinal));
    }
}
