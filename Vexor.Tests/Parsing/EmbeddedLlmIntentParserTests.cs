using Vexor.AI;
using Vexor.Domain.Intent;
using Vexor.IntentParsing;
using Vexor.Tests.TestDoubles;

namespace Vexor.Tests;

public sealed class EmbeddedLlmIntentParserTests
{
    [Fact]
    public async Task ParseAsync_ReturnsSemanticIntentFromEmbeddedInference()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();
        var parser = new EmbeddedLlmIntentParser(
            harness.ModelManager,
            new StubEmbeddedTextGenerator("""
                                          {"inputPath":"video.mp4","inputPaths":[],"goals":[{"kind":"extract_audio","parameters":{"format":"mp3"}}],"constraints":[{"kind":"output_format","value":"mp3","parameters":{}}],"preferences":[],"output":{"path":null,"containerFormat":"mp3","videoCodec":null,"audioCodec":null,"preset":null}}
                                          """));

        var result = await parser.ParseAsync("extract audio from video.mp4 and convert it to mp3");

        Assert.True(result.IsSuccess);
        Assert.Equal(nameof(EmbeddedLlmIntentParser), result.ParserName);
        Assert.Equal("video.mp4", result.Intent!.InputPath);
        Assert.Equal(IntentGoalKinds.ExtractAudio, result.Intent.Goals[0].Kind);
        Assert.Equal("mp3", result.Intent.Output.ContainerFormat);
    }

    [Fact]
    public async Task ParseAsync_FailsWhenEmbeddedInferenceReturnsInvalidJson()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();
        var parser = new EmbeddedLlmIntentParser(
            harness.ModelManager,
            new StubEmbeddedTextGenerator("not json"));

        var result = await parser.ParseAsync("make this smaller");

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Contains("invalid JSON", StringComparison.Ordinal));
    }

    [Fact]
    public async Task ParseAsync_FailsWhenEmbeddedInferenceReturnsUnsupportedGoal()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();
        var parser = new EmbeddedLlmIntentParser(
            harness.ModelManager,
            new StubEmbeddedTextGenerator("""
                                          {"inputPath":"video.mp4","inputPaths":[],"goals":[{"kind":"merge_clips","parameters":{}}],"constraints":[],"preferences":[],"output":{"path":null,"containerFormat":"mp4","videoCodec":null,"audioCodec":null,"preset":null}}
                                          """));

        var result = await parser.ParseAsync("merge clips");

        Assert.False(result.IsSuccess);
        Assert.Contains(result.Errors, error => error.Contains("unsupported or empty goal list", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ParseAsync_RemovesInventedSocialPresetWhenInstructionDoesNotMentionOne()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();
        var parser = new EmbeddedLlmIntentParser(
            harness.ModelManager,
            new StubEmbeddedTextGenerator("""
                                          {"inputPath":"video.mp4","inputPaths":[],"goals":[{"kind":"reduce_size","parameters":{}},{"kind":"reframe_social","parameters":{"platform":"reels"}}],"constraints":[{"kind":"compatibility","value":"reels","parameters":{}}],"preferences":[{"kind":"quality","value":"balanced","parameters":{}}],"output":{"path":null,"containerFormat":"mp4","videoCodec":null,"audioCodec":null,"preset":"reels"}}
                                          """));

        var result = await parser.ParseAsync("pega esse vídeo video.mp4 e deixa ele bem leve mas sem destruir a qualidade");

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReduceSize);
        Assert.DoesNotContain(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
        Assert.DoesNotContain(result.Intent.Constraints, constraint => constraint.Kind == IntentConstraintKinds.Compatibility);
        Assert.Null(result.Intent.Output.Preset);
    }

    [Fact]
    public async Task ParseAsync_RecoversAmbiguousSocialIntentWhenEmbeddedInferenceReturnsEmptyGoals()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();
        var parser = new EmbeddedLlmIntentParser(
            harness.ModelManager,
            new StubEmbeddedTextGenerator("""
                                          {"inputPath":null,"inputPaths":[],"goals":[],"constraints":[],"preferences":[],"output":{"path":null,"containerFormat":null,"videoCodec":null,"audioCodec":null,"preset":null}}
                                          """));

        var result = await parser.ParseAsync("quero deixar esse vídeo vertical tipo reels ou tiktok");

        Assert.True(result.IsSuccess);
        var socialGoal = Assert.Single(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
        Assert.Equal("vertical", socialGoal.Get("orientation"));
        Assert.Equal(
            $"{SocialPresetNames.InstagramReels}|{SocialPresetNames.TikTok}",
            socialGoal.Get("platform_candidates"));
    }

    [Fact]
    public async Task ParseAsync_RecoversSupportedSocialGoalWhenEmbeddedInferenceReturnsUnsupportedGoal()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();
        var parser = new EmbeddedLlmIntentParser(
            harness.ModelManager,
            new StubEmbeddedTextGenerator("""
                                          {"inputPath":null,"inputPaths":[],"goals":[{"kind":"merge_clips","parameters":{}}],"constraints":[],"preferences":[],"output":{"path":null,"containerFormat":null,"videoCodec":null,"audioCodec":null,"preset":null}}
                                          """));

        var result = await parser.ParseAsync("make this video vertical for reels");

        Assert.True(result.IsSuccess);
        var socialGoal = Assert.Single(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
        Assert.Equal(SocialPresetNames.InstagramReels, socialGoal.Get("platform"));
    }

    [Fact]
    public async Task ParseAsync_PreservesPartialStructuredSocialIntentWhenPlatformIsAmbiguous()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();
        var parser = new EmbeddedLlmIntentParser(
            harness.ModelManager,
            new StubEmbeddedTextGenerator("""
                                          {"inputPath":null,"inputPaths":[],"goals":[{"kind":"reframe_social","parameters":{"orientation":"vertical"}}],"constraints":[],"preferences":[],"output":{"path":null,"containerFormat":null,"videoCodec":null,"audioCodec":null,"preset":null}}
                                          """));

        var result = await parser.ParseAsync("make this video vertical for reels or tiktok");

        Assert.True(result.IsSuccess);
        var socialGoal = Assert.Single(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
        Assert.Null(socialGoal.Get("platform"));
        Assert.Equal("vertical", socialGoal.Get("orientation"));
        Assert.Equal(
            $"{SocialPresetNames.InstagramReels}|{SocialPresetNames.TikTok}",
            socialGoal.Get("platform_candidates"));
    }

    [Fact]
    public async Task ParseAsync_RemovesInventedInputPathWhenInstructionDidNotProvideOne()
    {
        using var harness = ModelManagerTestHarness.CreateExistingModel();
        var parser = new EmbeddedLlmIntentParser(
            harness.ModelManager,
            new StubEmbeddedTextGenerator("""
                                          {"inputPath":"video.mp4","inputPaths":[],"goals":[{"kind":"reframe_social","parameters":{"orientation":"vertical"}}],"constraints":[],"preferences":[],"output":{"path":null,"containerFormat":"mp4","videoCodec":null,"audioCodec":null,"preset":null}}
                                          """));

        var result = await parser.ParseAsync("quero deixar esse vídeo vertical tipo reels ou tiktok");

        Assert.True(result.IsSuccess);
        Assert.Null(result.Intent!.InputPath);
        Assert.Empty(result.Intent.InputPaths);
        var socialGoal = Assert.Single(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
        Assert.Equal(
            $"{SocialPresetNames.InstagramReels}|{SocialPresetNames.TikTok}",
            socialGoal.Get("platform_candidates"));
    }
}
