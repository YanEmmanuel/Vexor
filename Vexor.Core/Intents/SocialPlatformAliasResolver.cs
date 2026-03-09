using System.Text.RegularExpressions;

namespace Vexor.Domain.Intent;

public static class SocialPlatformAliasResolver
{
    private const char CandidateSeparator = '|';

    private static readonly Regex TikTokRegex = new(
        "\\b(?:tiktok|tik[\\s-]*tok|titktok)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex InstagramReelsRegex = new(
        "\\b(?:instagram\\s+reels?|insta\\s+reels?|reels?|rels)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex InstagramOnlyRegex = new(
        "\\binstagram\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex YoutubeShortsRegex = new(
        "\\b(?:youtube\\s+shorts?|yt\\s+shorts?|shorts?)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly IReadOnlyList<(string Preset, Regex Pattern)> PresetPatterns =
    [
        (SocialPresetNames.TikTok, TikTokRegex),
        (SocialPresetNames.InstagramReels, InstagramReelsRegex),
        (SocialPresetNames.YoutubeShorts, YoutubeShortsRegex)
    ];

    private static readonly Regex FlexibleChoiceRegex = new(
        "\\b(?:tanto\\s+faz(?:\\s+pra\\s+mim)?|qualquer\\s+um(?:\\s+serve)?|qualquer\\s+uma(?:\\s+serve)?|either\\s+is\\s+fine|either\\s+one\\s+is\\s+fine|any\\s+is\\s+fine|either\\s+works|whatever\\s+works|whichever\\s+works|whichever\\s+is\\s+better)\\b",
        RegexOptions.IgnoreCase | RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static IReadOnlyList<string> DetectMentionedPresets(string instruction, bool allowInstagramShortcut = false)
    {
        var matches = new List<(int Index, string Preset)>();

        foreach (var (preset, pattern) in PresetPatterns)
        {
            var match = pattern.Match(instruction);

            if (match.Success)
            {
                matches.Add((match.Index, preset));
            }
        }

        if (allowInstagramShortcut)
        {
            var instagramMatch = InstagramOnlyRegex.Match(instruction);

            if (instagramMatch.Success)
            {
                matches.Add((instagramMatch.Index, SocialPresetNames.InstagramReels));
            }
        }

        return matches
            .OrderBy(match => match.Index)
            .Select(match => match.Preset)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static string? ResolvePreset(string instruction, bool allowInstagramShortcut = false)
    {
        var mentioned = DetectMentionedPresets(instruction, allowInstagramShortcut);

        return mentioned.Count switch
        {
            0 => null,
            1 => mentioned[0],
            _ when AllowsFlexibleChoice(instruction) => ChooseFlexibleDefault(mentioned),
            _ => null
        };
    }

    public static bool AllowsFlexibleChoice(string instruction)
    {
        return FlexibleChoiceRegex.IsMatch(instruction);
    }

    public static string? Normalize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var normalized = value.Trim().Trim('"', '\'').Replace('_', ' ').Replace('-', ' ').ToLowerInvariant();

        return normalized switch
        {
            "tiktok" or "tik tok" or "tik tok" or "titktok" => SocialPresetNames.TikTok,
            "reels" or "rels" or "instagram" or "instagram reel" or "instagram reels" or "insta reel" or "insta reels" => SocialPresetNames.InstagramReels,
            "shorts" or "youtube short" or "youtube shorts" or "yt short" or "yt shorts" => SocialPresetNames.YoutubeShorts,
            "whatsapp" => SocialPresetNames.Whatsapp,
            "discord" => SocialPresetNames.Discord,
            _ => null
        };
    }

    public static string GetDisplayName(string preset)
    {
        return Normalize(preset) switch
        {
            SocialPresetNames.TikTok => "TikTok",
            SocialPresetNames.InstagramReels => "Instagram Reels",
            SocialPresetNames.YoutubeShorts => "YouTube Shorts",
            SocialPresetNames.Whatsapp => "WhatsApp",
            SocialPresetNames.Discord => "Discord",
            _ => preset
        };
    }

    private static string ChooseFlexibleDefault(IReadOnlyList<string> mentioned)
    {
        return mentioned.Contains(SocialPresetNames.TikTok, StringComparer.OrdinalIgnoreCase)
            ? SocialPresetNames.TikTok
            : mentioned[0];
    }

    public static string SerializeCandidates(IEnumerable<string> presets)
    {
        return string.Join(
            CandidateSeparator,
            presets
                .Select(Normalize)
                .Where(preset => !string.IsNullOrWhiteSpace(preset))
                .Cast<string>()
                .Distinct(StringComparer.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<string> ParseCandidates(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Array.Empty<string>();
        }

        return value
            .Split(CandidateSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Normalize)
            .Where(preset => !string.IsNullOrWhiteSpace(preset))
            .Cast<string>()
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
