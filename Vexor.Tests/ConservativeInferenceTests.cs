using Vexor.Domain.Intent;
using Vexor.IntentParsing;

namespace Vexor.Tests;

public sealed class ConservativeInferenceTests
{
    private readonly RuleBasedIntentParser _parser = new();

    [Fact]
    public async Task ParseAsync_DoesNotInventSocialGoalForBalancedCompressionRequest()
    {
        var result = await _parser.ParseAsync("pega esse vídeo /tmp/video.mp4 e deixa ele bem leve mas sem destruir a qualidade");

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReduceSize);
        Assert.DoesNotContain(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
    }

    [Fact]
    public async Task ParseAsync_DoesNotInventSocialGoalForExtractAudioRequest()
    {
        var result = await _parser.ParseAsync("extrai o áudio desse vídeo /tmp/video.mp4");

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ExtractAudio);
        Assert.DoesNotContain(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
    }

    [Fact]
    public async Task ParseAsync_DoesNotInventSocialGoalForTrimRequest()
    {
        var result = await _parser.ParseAsync("corta esse vídeo /tmp/video.mp4 dos 5 aos 15 segundos");

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.TrimTime);
        Assert.DoesNotContain(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
    }
}
