using Vexor.Domain.Intent;
using Vexor.Planning.Presets;

namespace Vexor.Tests;

public sealed class SocialPresetCatalogTests
{
    [Fact]
    public void TryGet_TikTok_ReturnsVerticalPreset()
    {
        var found = SocialPresetCatalog.TryGet(SocialPresetNames.TikTok, out var preset);

        Assert.True(found);
        Assert.Equal(1080, preset.TargetWidth);
        Assert.Equal(1920, preset.TargetHeight);
        Assert.Equal("9:16", preset.AspectRatio);
        Assert.Equal("mp4", preset.ContainerFormat);
    }
}
