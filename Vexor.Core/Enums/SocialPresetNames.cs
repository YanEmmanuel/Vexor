namespace Vexor.Domain.Intent;

public static class SocialPresetNames
{
    public const string TikTok = "tiktok";
    public const string InstagramReels = "instagram_reels";
    public const string YoutubeShorts = "youtube_shorts";
    public const string Whatsapp = "whatsapp";
    public const string Discord = "discord";

    public static readonly IReadOnlySet<string> All = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        TikTok,
        InstagramReels,
        YoutubeShorts,
        Whatsapp,
        Discord
    };
}
