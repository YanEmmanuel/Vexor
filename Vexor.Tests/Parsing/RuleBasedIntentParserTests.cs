using Vexor.Domain.Intent;
using Vexor.IntentParsing;

namespace Vexor.Tests;

public sealed class RuleBasedIntentParserTests
{
    private readonly RuleBasedIntentParser _parser = new();

    [Fact]
    public async Task ParseAsync_ReturnsPartialSocialIntentForAmbiguousPortugueseRequest()
    {
        var result = await _parser.ParseAsync("quero deixar esse vídeo vertical tipo reels ou tiktok");

        Assert.True(result.IsSuccess);
        var socialGoal = Assert.Single(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
        Assert.Null(socialGoal.Get("platform"));
        Assert.Equal("vertical", socialGoal.Get("orientation"));
        Assert.Equal(
            $"{SocialPresetNames.InstagramReels}|{SocialPresetNames.TikTok}",
            socialGoal.Get("platform_candidates"));
        Assert.Null(result.Intent.InputPath);
    }

    [Fact]
    public async Task ParseAsync_ParsesCompoundTrimAndTikTokReframeRequest()
    {
        var result = await _parser.ParseAsync("cut video.mp4 from 00:10 to 00:25 and make it vertical for TikTok");

        Assert.True(result.IsSuccess);
        Assert.Equal("video.mp4", result.Intent!.InputPath);
        Assert.Collection(result.Intent.Goals,
            goal =>
            {
                Assert.Equal(IntentGoalKinds.TrimTime, goal.Kind);
                Assert.Equal("00:10", goal.Get("start"));
                Assert.Equal("00:25", goal.Get("end"));
            },
            goal =>
            {
                Assert.Equal(IntentGoalKinds.ReframeSocial, goal.Kind);
                Assert.Equal(SocialPresetNames.TikTok, goal.Get("platform"));
            });
        Assert.Contains(result.Intent.Constraints, constraint =>
            constraint.Kind == IntentConstraintKinds.Compatibility && constraint.Value == SocialPresetNames.TikTok);
    }

    [Fact]
    public async Task ParseAsync_ParsesExtractAudioAndConvertRequest()
    {
        var result = await _parser.ParseAsync("extract audio from video.mp4 and convert it to mp3");

        Assert.True(result.IsSuccess);
        Assert.Equal("video.mp4", result.Intent!.InputPath);
        Assert.Contains(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ExtractAudio);
        Assert.Contains(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ConvertFormat && goal.Get("format") == "mp3");
        Assert.Equal("mp3", result.Intent.Output.ContainerFormat);
    }

    [Fact]
    public async Task ParseAsync_ParsesWhatsappCompatibilityAndSizeGoal()
    {
        var result = await _parser.ParseAsync("make video.mp4 smaller and compatible with WhatsApp");

        Assert.True(result.IsSuccess);
        Assert.Equal("video.mp4", result.Intent!.InputPath);
        Assert.Contains(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ReduceSize);
        Assert.Contains(result.Intent.Constraints, constraint =>
            constraint.Kind == IntentConstraintKinds.Compatibility && constraint.Value == SocialPresetNames.Whatsapp);
    }

    [Fact]
    public async Task ParseAsync_ParsesCropAndBalancedQualityPreference()
    {
        var result = await _parser.ParseAsync("crop video.mp4 to 9:16 and keep quality balanced");

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.CropFrame && goal.Get("aspect_ratio") == "9:16");
        Assert.Contains(result.Intent.Preferences, preference =>
            preference.Kind == IntentPreferenceKinds.Quality && preference.Value == "balanced");
    }

    [Fact]
    public async Task ParseAsync_ParsesSelectableSubtitleAttachmentRequest()
    {
        var result = await _parser.ParseAsync("inject subtitles from captions.srt into video.mp4 as selectable track");

        Assert.True(result.IsSuccess);
        Assert.Equal("video.mp4", result.Intent!.InputPath);
        var subtitleGoal = Assert.Single(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.AttachSubtitles);
        Assert.Equal("captions.srt", subtitleGoal.Get("subtitle_file"));
        Assert.DoesNotContain(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.BurnSubtitles);
    }

    [Fact]
    public async Task ParseAsync_ParsesGenericSubtitleRequestAsSemanticAddSubtitlesGoal()
    {
        var result = await _parser.ParseAsync("ah quero coloca a legenda captions.srt no video video.mp4 a legenda e em portugues");

        Assert.True(result.IsSuccess);
        Assert.Equal("video.mp4", result.Intent!.InputPath);
        var subtitleGoal = Assert.Single(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.AddSubtitles);
        Assert.Equal("captions.srt", subtitleGoal.Get("subtitle_file"));
        Assert.Null(subtitleGoal.Get("mode"));
    }

    [Fact]
    public async Task ParseAsync_ParsesGenericColorFilterRequestAsSemanticGoal()
    {
        var result = await _parser.ParseAsync("quero filtro de cor no video.mp4");

        Assert.True(result.IsSuccess);
        Assert.Equal("video.mp4", result.Intent!.InputPath);
        var colorGoal = Assert.Single(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ApplyColorFilter);
        Assert.Null(colorGoal.Get("style"));
    }

    [Fact]
    public async Task ParseAsync_ParsesAdvancedFfmpegDirectives()
    {
        var result = await _parser.ParseAsync("process video.mp4 ffmpeg args: -crf 18 -preset slow video filter: eq=contrast=1.15");

        Assert.True(result.IsSuccess);
        Assert.Equal("video.mp4", result.Intent!.InputPath);
        var advancedGoal = Assert.Single(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.AdvancedFfmpeg);
        Assert.Equal("-crf 18 -preset slow", advancedGoal.Get("ffmpeg_args"));
        Assert.Equal("eq=contrast=1.15", advancedGoal.Get("video_filter"));
    }

    [Theory]
    [InlineData("corta video.mp4 do começo até uns 20 segundos", "0", "20", "true")]
    [InlineData("deixa só os primeiros 20 segundos de video.mp4", "0", "20", null)]
    [InlineData("keep just the first 20 seconds of video.mp4", "0", "20", null)]
    [InlineData("trim video.mp4 to about 20 seconds", "0", "20", "true")]
    public async Task ParseAsync_ParsesImplicitBeginningTrimRequests(
        string instruction,
        string expectedStart,
        string expectedEnd,
        string? expectedApproximate)
    {
        var result = await _parser.ParseAsync(instruction);

        Assert.True(result.IsSuccess);
        var trimGoal = Assert.Single(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.TrimTime);
        Assert.Equal(expectedStart, trimGoal.Get("start"));
        Assert.Equal(expectedEnd, trimGoal.Get("end"));
        Assert.Equal(expectedApproximate, trimGoal.Get("approximate"));
    }

    [Fact]
    public async Task ParseAsync_InfersSizeAndCropSafetyForTikTokPostingRequest()
    {
        var result = await _parser.ParseAsync("faz esse vídeo /tmp/video.mp4 ficar bom pra postar no tiktok, mas sem cortar coisa importante e sem ficar pesado demais");

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial && goal.Get("platform") == SocialPresetNames.TikTok);
        Assert.Contains(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ReduceSize);
        Assert.Contains(result.Intent.Preferences, preference => preference.Kind == IntentPreferenceKinds.CropSafety && preference.Value == "high");
    }

    [Fact]
    public async Task ParseAsync_InfersBalancedCompressionWithoutInventingSocialPreset()
    {
        var result = await _parser.ParseAsync("pega esse vídeo /tmp/video.mp4 e deixa ele bem leve mas sem destruir a qualidade");

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReduceSize);
        Assert.Contains(result.Intent.Preferences, preference => preference.Kind == IntentPreferenceKinds.Quality && preference.Value == "balanced");
        Assert.DoesNotContain(result.Intent.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
        Assert.Null(result.Intent.Output.Preset);
    }

    [Fact]
    public async Task ParseAsync_UsesFlexibleDefaultForAmbiguousPlatformAliases()
    {
        var result = await _parser.ParseAsync("quero deixar esse vídeo /tmp/video.mp4 vertical tipo reels ou tiktok, tanto faz");

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial && goal.Get("platform") == SocialPresetNames.TikTok);
        Assert.Contains(result.Intent.Preferences, preference => preference.Kind == IntentPreferenceKinds.Flexibility && preference.Value == "high");
        Assert.Contains(result.Intent.Constraints, constraint => constraint.Kind == IntentConstraintKinds.Compatibility && constraint.Value == SocialPresetNames.TikTok);
    }

    [Fact]
    public async Task ParseAsync_NormalizesReelsAliasToInstagramReels()
    {
        var result = await _parser.ParseAsync("make /tmp/video.mp4 vertical for reels");

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial && goal.Get("platform") == SocialPresetNames.InstagramReels);
    }

    [Theory]
    [InlineData("quero deixar esse vídeo bom para reels", SocialPresetNames.InstagramReels)]
    [InlineData("quero deixar esse vídeo bom para instagram reels", SocialPresetNames.InstagramReels)]
    [InlineData("quero deixar esse vídeo bom para insta reels", SocialPresetNames.InstagramReels)]
    [InlineData("quero deixar esse vídeo bom para tik tok", SocialPresetNames.TikTok)]
    [InlineData("quero deixar esse vídeo bom para tiktok", SocialPresetNames.TikTok)]
    [InlineData("quero deixar esse vídeo bom para shorts", SocialPresetNames.YoutubeShorts)]
    [InlineData("quero deixar esse vídeo bom para youtube shorts", SocialPresetNames.YoutubeShorts)]
    [InlineData("quero deixar esse vídeo bom para yt shorts", SocialPresetNames.YoutubeShorts)]
    [InlineData("make this video good for reels", SocialPresetNames.InstagramReels)]
    [InlineData("make this video good for tik tok", SocialPresetNames.TikTok)]
    [InlineData("make this video good for shorts", SocialPresetNames.YoutubeShorts)]
    public async Task ParseAsync_NormalizesSocialAliasesAcrossPortugueseAndEnglish(string instruction, string expectedPlatform)
    {
        var result = await _parser.ParseAsync(instruction);

        Assert.True(result.IsSuccess);
        var socialGoal = Assert.Single(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
        Assert.Equal(expectedPlatform, socialGoal.Get("platform"));
    }

    [Theory]
    [InlineData("quero deixar esse vídeo vertical")]
    [InlineData("deixa esse vídeo em pé")]
    [InlineData("deixa esse vídeo em formato vertical")]
    [InlineData("make this video vertical")]
    [InlineData("make this portrait")]
    [InlineData("turn this into vertical video")]
    public async Task ParseAsync_DetectsVerticalIntentWithoutExplicitPlatform(string instruction)
    {
        var result = await _parser.ParseAsync(instruction);

        Assert.True(result.IsSuccess);
        var cropGoal = Assert.Single(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.CropFrame);
        Assert.Equal("9:16", cropGoal.Get("aspect_ratio"));
        Assert.Contains(result.Intent.Constraints, constraint =>
            constraint.Kind == IntentConstraintKinds.AspectRatio &&
            constraint.Value == "9:16");
    }

    [Theory]
    [InlineData("quero deixar this video vertical for reels", SocialPresetNames.InstagramReels)]
    [InlineData("make esse vídeo bom para tiktok", SocialPresetNames.TikTok)]
    [InlineData("quero deixar esse vídeo vertical for shorts", SocialPresetNames.YoutubeShorts)]
    public async Task ParseAsync_HandlesMixedLanguageSocialRequests(string instruction, string expectedPlatform)
    {
        var result = await _parser.ParseAsync(instruction);

        Assert.True(result.IsSuccess);
        Assert.Contains(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial && goal.Get("platform") == expectedPlatform);
    }

    [Theory]
    [InlineData("quero deixar esse vídeo vertical tipo rels ou titktok", $"{SocialPresetNames.InstagramReels}|{SocialPresetNames.TikTok}")]
    [InlineData("deixa esse video bom pra tik tok", SocialPresetNames.TikTok)]
    public async Task ParseAsync_RecoversReasonableSocialTypos(string instruction, string expectedPlatformValue)
    {
        var result = await _parser.ParseAsync(instruction);

        Assert.True(result.IsSuccess);
        var socialGoal = Assert.Single(result.Intent!.Goals, goal => goal.Kind == IntentGoalKinds.ReframeSocial);
        Assert.Equal(expectedPlatformValue, socialGoal.Get("platform") ?? socialGoal.Get("platform_candidates"));
    }
}
