using Vexor.Domain.Intent;

namespace Vexor.Planning.Presets;

public static class SocialPresetCatalog
{
    private static readonly IReadOnlyDictionary<string, SocialPresetDefinition> Presets =
        new Dictionary<string, SocialPresetDefinition>(StringComparer.OrdinalIgnoreCase)
        {
            [SocialPresetNames.TikTok] = new()
            {
                Name = SocialPresetNames.TikTok,
                TargetWidth = 1080,
                TargetHeight = 1920,
                AspectRatio = "9:16",
                Crf = "23",
                AudioBitrate = "128k"
            },
            [SocialPresetNames.InstagramReels] = new()
            {
                Name = SocialPresetNames.InstagramReels,
                TargetWidth = 1080,
                TargetHeight = 1920,
                AspectRatio = "9:16",
                Crf = "22",
                AudioBitrate = "128k"
            },
            [SocialPresetNames.YoutubeShorts] = new()
            {
                Name = SocialPresetNames.YoutubeShorts,
                TargetWidth = 1080,
                TargetHeight = 1920,
                AspectRatio = "9:16",
                Crf = "22",
                AudioBitrate = "160k"
            },
            [SocialPresetNames.Whatsapp] = new()
            {
                Name = SocialPresetNames.Whatsapp,
                TargetWidth = 1280,
                TargetHeight = 720,
                ContainerFormat = "mp4",
                VideoPreset = "veryfast",
                Crf = "30",
                AudioBitrate = "96k"
            },
            [SocialPresetNames.Discord] = new()
            {
                Name = SocialPresetNames.Discord,
                TargetWidth = 1280,
                TargetHeight = 720,
                ContainerFormat = "mp4",
                VideoPreset = "fast",
                Crf = "28",
                AudioBitrate = "128k"
            }
        };

    public static bool TryGet(string? name, out SocialPresetDefinition preset)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            preset = null!;
            return false;
        }

        return Presets.TryGetValue(name, out preset!);
    }
}
