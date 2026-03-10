using Vexor.Domain.Intent;
using Vexor.IntentResolution;

namespace Vexor.Tests;

public sealed class IntentEnricherTests
{
    private readonly IntentEnricher _enricher = new();

    [Fact]
    public void Enrich_DefaultsExtractAudioToMp3AndAddsConvertGoal()
    {
        var result = _enricher.Enrich(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ExtractAudio
                }
            ]
        }, "extract audio from video.mp4", 0.72d);

        Assert.Equal("mp3", result.Output.ContainerFormat);
        Assert.Contains(result.Goals, goal => goal.Kind == IntentGoalKinds.ConvertFormat && goal.Get("format") == "mp3");
    }

    [Fact]
    public void Enrich_AddsReduceSizeForWhatsappCompatibility()
    {
        var result = _enricher.Enrich(new MediaIntent
        {
            InputPath = "video.mp4",
            Constraints =
            [
                new IntentConstraint
                {
                    Kind = IntentConstraintKinds.Compatibility,
                    Value = SocialPresetNames.Whatsapp
                }
            ]
        }, "make video.mp4 compatible with WhatsApp", 0.70d);

        Assert.Contains(result.Goals, goal => goal.Kind == IntentGoalKinds.ReduceSize);
        Assert.Equal("mp4", result.Output.ContainerFormat);
        Assert.Equal(SocialPresetNames.Whatsapp, result.Output.Preset);
    }

    [Fact]
    public void Enrich_AddsReframeGoalForTikTokConstraint()
    {
        var result = _enricher.Enrich(new MediaIntent
        {
            InputPath = "video.mp4",
            Constraints =
            [
                new IntentConstraint
                {
                    Kind = IntentConstraintKinds.Compatibility,
                    Value = SocialPresetNames.TikTok
                }
            ]
        }, "make video.mp4 vertical for TikTok", 0.70d);

        Assert.Contains(result.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial && goal.Get("platform") == SocialPresetNames.TikTok);
        Assert.Equal("mp4", result.Output.ContainerFormat);
    }

    [Fact]
    public void Enrich_DefaultsReduceSizeQualityToSmall()
    {
        var result = _enricher.Enrich(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ]
        }, "make video.mp4 smaller", 0.90d);

        Assert.Contains(result.Preferences, preference =>
            preference.Kind == IntentPreferenceKinds.Quality && preference.Value == "small");
    }

    [Fact]
    public void Enrich_BackfillsImplicitTrimGoalWhenParserMissesIt()
    {
        var result = _enricher.Enrich(new MediaIntent
        {
            InputPath = "video.mp4",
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
        }, "deixa video.mp4 só do começo até uns 20 segundos e ideal pra TikTok", 0.72d);

        var trimGoal = Assert.Single(result.Goals, goal => goal.Kind == IntentGoalKinds.TrimTime);
        Assert.Equal("0", trimGoal.Get("start"));
        Assert.Equal("20", trimGoal.Get("end"));
        Assert.Equal("true", trimGoal.Get("approximate"));
    }

    [Fact]
    public void Enrich_DefaultsGenericSubtitleRequestsToBurnMode()
    {
        var result = _enricher.Enrich(new MediaIntent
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
        }, "add captions.srt to video.mp4", 0.82d);

        var goal = Assert.Single(result.Goals);
        Assert.Equal("burn", goal.Get("mode"));
    }
}
