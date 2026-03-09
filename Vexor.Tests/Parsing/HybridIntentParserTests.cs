using Vexor.Domain.Intent;
using Vexor.IntentParsing;
using Vexor.Tests.TestDoubles;

namespace Vexor.Tests;

public sealed class HybridIntentParserTests
{
    [Fact]
    public async Task ParseAsync_UsesRuleParserWhenConfidenceIsHigh()
    {
        var ruleParser = new StubIntentParser(IntentParseResult.Success(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ]
        }, 0.95d, "rule"));
        var llmParser = new StubIntentParser(IntentParseResult.Failure("LLM should not be called"));
        var parser = new HybridIntentParser(ruleParser, llmParser);

        var result = await parser.ParseAsync("make video.mp4 smaller");

        Assert.True(result.IsSuccess);
        Assert.Equal("rule", result.ParserName);
        Assert.Equal(1, ruleParser.CallCount);
        Assert.Equal(0, llmParser.CallCount);
    }

    [Fact]
    public async Task ParseAsync_FallsBackToLlmWhenRuleParserIsLowConfidence()
    {
        var ruleParser = new StubIntentParser(IntentParseResult.Success(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ]
        }, 0.60d, "rule"));
        var llmParser = new StubIntentParser(IntentParseResult.Success(new MediaIntent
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
        }, 0.72d, "llm"));
        var parser = new HybridIntentParser(ruleParser, llmParser);

        var result = await parser.ParseAsync("make video.mp4 vertical for TikTok");

        Assert.True(result.IsSuccess);
        Assert.Equal("llm", result.ParserName);
        Assert.Equal(1, llmParser.CallCount);
    }

    [Fact]
    public async Task ParseAsync_ReturnsRuleFallbackWhenLlmFails()
    {
        var ruleParser = new StubIntentParser(IntentParseResult.Success(new MediaIntent
        {
            InputPath = "video.mp4",
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReduceSize
                }
            ]
        }, 0.70d, "rule"));
        var llmParser = new StubIntentParser(IntentParseResult.Failure("Embedded inference unavailable"));
        var parser = new HybridIntentParser(ruleParser, llmParser);

        var result = await parser.ParseAsync("make video.mp4 smaller");

        Assert.True(result.IsSuccess);
        Assert.Equal("rule", result.ParserName);
        Assert.Equal(IntentGoalKinds.ReduceSize, result.Intent!.Goals[0].Kind);
    }

    [Fact]
    public async Task ParseAsync_ReturnsRuleFallbackForPartialAmbiguousSocialIntentWhenLlmFails()
    {
        var ruleParser = new StubIntentParser(IntentParseResult.Success(new MediaIntent
        {
            Goals =
            [
                new IntentGoal
                {
                    Kind = IntentGoalKinds.ReframeSocial,
                    Parameters = new Dictionary<string, string?>
                    {
                        ["orientation"] = "vertical",
                        ["platform_candidates"] = $"{SocialPresetNames.InstagramReels}|{SocialPresetNames.TikTok}"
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
        }, 0.72d, "rule"));
        var llmParser = new StubIntentParser(IntentParseResult.Failure("Embedded inference unavailable"));
        var parser = new HybridIntentParser(ruleParser, llmParser);

        var result = await parser.ParseAsync("make this video vertical for reels or tiktok");

        Assert.True(result.IsSuccess);
        Assert.Equal("rule", result.ParserName);
        var socialGoal = Assert.Single(result.Intent!.Goals);
        Assert.Equal(IntentGoalKinds.ReframeSocial, socialGoal.Kind);
        Assert.Equal("vertical", socialGoal.Get("orientation"));
        Assert.Equal($"{SocialPresetNames.InstagramReels}|{SocialPresetNames.TikTok}", socialGoal.Get("platform_candidates"));
    }
}
