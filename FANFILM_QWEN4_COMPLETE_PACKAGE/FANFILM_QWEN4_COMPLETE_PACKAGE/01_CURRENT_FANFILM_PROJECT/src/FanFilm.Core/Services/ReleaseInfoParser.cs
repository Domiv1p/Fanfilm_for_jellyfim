using System.Text.RegularExpressions;
using FanFilm.Core.Models;

namespace FanFilm.Core.Services;

public sealed record ParsedReleaseInfo(
    SourceQuality Quality,
    string QualityLabel,
    string? VideoCodec,
    string? AudioCodec,
    string? AudioLabel,
    string? DynamicRange,
    string? Container,
    int? Year,
    int? Season,
    int? Episode);

/// <summary>
/// Lawful release-name and stream metadata parser extracted from FanFilm/PTW
/// (PTN/, source_utils.py, videoquality.py). Returns null/Unknown when data is absent;
/// never fabricates metadata.
/// </summary>
public static partial class ReleaseInfoParser
{
    public static ParsedReleaseInfo Parse(string? nameOrFile)
    {
        if (string.IsNullOrWhiteSpace(nameOrFile))
        {
            return new ParsedReleaseInfo(SourceQuality.Unknown, "unknown", null, null, null, null, null, null, null, null);
        }

        var quality = ParseQuality(nameOrFile);
        var qLabel = quality == SourceQuality.Unknown ? "unknown" : $"{(int)quality}p";
        var vCodec = ParseVideoCodec(nameOrFile);
        var aCodec = ParseAudioCodec(nameOrFile);
        var aLabel = ParsePolishAudioTag(nameOrFile);
        var hdr = ParseDynamicRange(nameOrFile);
        var container = ParseContainer(nameOrFile);
        var year = TitleNormalizer.ExtractYear(nameOrFile);
        var (season, episode) = TitleNormalizer.ExtractSeasonEpisode(nameOrFile);

        return new ParsedReleaseInfo(quality, qLabel, vCodec, aCodec, aLabel, hdr, container, year, season, episode);
    }

    private static SourceQuality ParseQuality(string s)
    {
        if (UhdRegex().IsMatch(s)) return SourceQuality.UHD4K;
        if (FhdRegex().IsMatch(s)) return SourceQuality.FullHD1080;
        if (HdRegex().IsMatch(s)) return SourceQuality.HD720;
        if (SdRegex().IsMatch(s)) return SourceQuality.SD;
        return SourceQuality.Unknown;
    }

    private static string? ParseVideoCodec(string s)
    {
        if (Av1Regex().IsMatch(s)) return "av1";
        if (HevcRegex().IsMatch(s)) return "hevc";
        if (AvcRegex().IsMatch(s)) return "h264";
        if (XvidRegex().IsMatch(s)) return "xvid";
        return null;
    }

    private static string? ParseAudioCodec(string s)
    {
        if (AtmosRegex().IsMatch(s)) return "atmos";
        if (Eac3Regex().IsMatch(s)) return "eac3";
        if (Ac3Regex().IsMatch(s)) return "ac3";
        if (DtsRegex().IsMatch(s)) return "dts";
        if (AacRegex().IsMatch(s)) return "aac";
        if (FlacRegex().IsMatch(s)) return "flac";
        return null;
    }

    private static string? ParsePolishAudioTag(string s)
    {
        if (LektorRegex().IsMatch(s)) return "PL Lektor";
        if (DubbingRegex().IsMatch(s)) return "PL Dubbing";
        if (NapisyRegex().IsMatch(s)) return "PL Napisy";
        if (PlTagRegex().IsMatch(s)) return "PL";
        return null;
    }

    private static string? ParseDynamicRange(string s)
    {
        if (DvRegex().IsMatch(s)) return "Dolby Vision";
        if (Hdr10PlusRegex().IsMatch(s)) return "HDR10+";
        if (HdrRegex().IsMatch(s)) return "HDR";
        return null;
    }

    private static string? ParseContainer(string s)
    {
        var ext = Path.GetExtension(s).TrimStart('.').ToLowerInvariant();
        return ext is "mp4" or "mkv" or "avi" or "mov" or "m4v" or "webm" or "ts" or "m2ts" or "m3u8" ? ext : null;
    }

    [GeneratedRegex(@"\b(2160p|4k|uhd)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex UhdRegex();

    [GeneratedRegex(@"\b(1080p|fhd|fullhd)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex FhdRegex();

    [GeneratedRegex(@"\b(720p)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex HdRegex();

    [GeneratedRegex(@"\b(480p|576p|dvdrip|sdtv)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex SdRegex();

    [GeneratedRegex(@"\b(av1)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex Av1Regex();

    [GeneratedRegex(@"\b(x265|h\.?265|hevc)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex HevcRegex();

    [GeneratedRegex(@"\b(x264|h\.?264|avc)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex AvcRegex();

    [GeneratedRegex(@"\b(xvid|divx)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex XvidRegex();

    [GeneratedRegex(@"\b(atmos)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex AtmosRegex();

    [GeneratedRegex(@"\b(eac3|e-ac3|ddp5\.1|ddp)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex Eac3Regex();

    [GeneratedRegex(@"\b(ac3|dd5\.1)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex Ac3Regex();

    [GeneratedRegex(@"\b(dts-hd|dts)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex DtsRegex();

    [GeneratedRegex(@"\b(aac)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex AacRegex();

    [GeneratedRegex(@"\b(flac)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex FlacRegex();

    [GeneratedRegex(@"\b(lektor|lekt|pl\.?lektor)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex LektorRegex();

    [GeneratedRegex(@"\b(dubbing|dub\.?pl|pl\.?dub)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex DubbingRegex();

    [GeneratedRegex(@"\b(napisy|sub\.?pl|pl\.?sub)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex NapisyRegex();

    [GeneratedRegex(@"(?:^|[.\s_\-\[\(])(PL)(?:$|[.\s_\-\]\)])", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex PlTagRegex();

    [GeneratedRegex(@"\b(dv|dovi|dolby\.?vision)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex DvRegex();

    [GeneratedRegex(@"\b(hdr10\+|hdr10plus)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex Hdr10PlusRegex();

    [GeneratedRegex(@"\b(hdr10|hdr)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex HdrRegex();
}
