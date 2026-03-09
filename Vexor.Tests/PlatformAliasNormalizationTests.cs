using Vexor.Domain.Intent;

namespace Vexor.Tests;

public sealed class PlatformAliasNormalizationTests
{
    [Theory]
    [InlineData("reels", SocialPresetNames.InstagramReels)]
    [InlineData("instagram reels", SocialPresetNames.InstagramReels)]
    [InlineData("insta reels", SocialPresetNames.InstagramReels)]
    [InlineData("instagram", SocialPresetNames.InstagramReels)]
    [InlineData("tik tok", SocialPresetNames.TikTok)]
    [InlineData("tik-tok", SocialPresetNames.TikTok)]
    [InlineData("tiktok", SocialPresetNames.TikTok)]
    [InlineData("shorts", SocialPresetNames.YoutubeShorts)]
    [InlineData("youtube shorts", SocialPresetNames.YoutubeShorts)]
    [InlineData("yt shorts", SocialPresetNames.YoutubeShorts)]
    [InlineData("rels", SocialPresetNames.InstagramReels)]
    [InlineData("titktok", SocialPresetNames.TikTok)]
    public void Normalize_ReturnsExpectedPreset(string alias, string expectedPreset)
    {
        Assert.Equal(expectedPreset, SocialPlatformAliasResolver.Normalize(alias));
    }

    [Fact]
    public void DetectMentionedPresets_UsesInstagramShortcutWhenVerticalShortFormContextExists()
    {
        var presets = SocialPlatformAliasResolver.DetectMentionedPresets(
            "make this vertical for instagram",
            allowInstagramShortcut: true);

        Assert.Single(presets);
        Assert.Equal(SocialPresetNames.InstagramReels, presets[0]);
    }

    [Theory]
    [InlineData("tanto faz")]
    [InlineData("qualquer um serve")]
    [InlineData("either is fine")]
    [InlineData("any is fine")]
    [InlineData("whichever works")]
    public void AllowsFlexibleChoice_RecognizesPortugueseAndEnglishFlexibilityPhrases(string instruction)
    {
        Assert.True(SocialPlatformAliasResolver.AllowsFlexibleChoice(instruction));
    }
}
