using System.Globalization;
using System.Text.RegularExpressions;

namespace FanFilm.Core.Services;

/// <summary>
/// Resolution / codec / language extractor for legacy FanFilm source names.
/// C# port of <c>ptw.libraries.videoquality</c> plus the parts of <c>PTN/parse.py</c>
/// and <c>source_utils.py</c> that FanFilm scrapers rely on: resolution, container,
/// codec, HDR/Dolby Vision markers, Polish audio tags (<c>PL Lektor</c>, <c>PL Dubbing</c>,
/// <c>PL Napisy</c>), year and SxxExx.
/// </summary>
public static partial class SourceQualityParser
{
    private static readonly string[] QualityTokens =
        ["2160p", "1440p", "1080p", "720p", "576p", "480p", "360p"];

    private static readonly string[] AudioTagTokens =
        ["LEKTOR", "DUBBING", "NAPISY",
            "DOLBY 5.1", "DOLBY", "DDP5.1", "DDP", "AAC", "MP3", "AC3", "DTS"];

    /// <summary>
    /// Matches an optional Polish language marker followed by an audio-type word,
    /// tolerating every separator legacy FanFilm releases use:
    /// <c>PL.LEKTOR</c>, <c>PL LEKTOR</c>, <c>PL-LEKTOR</c>, <c>[PL Lektor]</c>,
    /// and the bare <c>LEKTOR</c>. This replaces the Python
    /// <c>"PL LEKTOR" in label</c> style checks, which silently dropped the
    /// language marker whenever a release used a dot instead of a space.
    /// </summary>
    [GeneratedRegex(@"\b(?:PL[\s._-]+)?(LEKTOR|DUBBING|NAPISY)\b", RegexOptions.IgnoreCase | RegexOptions.Compiled)]
    private static partial Regex PolishAudioRegex();

    private static readonly string[] ContainerTokens = ["MKV", "MP4", "AVI", "WMV", "MOV", "TS", "M2TS", "ISO"];
    private static readonly string[] CodecTokens = ["X264", "X265", "H264", "H265", "HEVC", "AV1", "XVID", "DIVX", "VP9"];

    /// <summary>Parses a raw source label such as <c>"Movie.Name.2019.1080p.Bluray.x264-GRP [PL Lektor]"</c>.</summary>
    public static ParsedSourceQuality Parse(string? rawLabel)
    {
        var result = new ParsedSourceQuality();
        if (string.IsNullOrWhiteSpace(rawLabel))
        {
            return result;
        }

        var label = rawLabel.Trim();
        var upper = label.ToUpperInvariant();
        result.RawLabel = label;

        var heightMatch = ResolutionRegex().Match(upper);
        if (heightMatch.Success && int.TryParse(heightMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var height))
        {
            result.Height = height;
            result.Quality = MapHeight(height);
            result.QualityLabel = $"{height}p";
        }
        else
        {
            foreach (var token in QualityTokens)
            {
                if (!upper.Contains(token, StringComparison.Ordinal))
                {
                    continue;
                }

                var numeric = new string(token.TakeWhile(char.IsDigit).ToArray());
                if (int.TryParse(numeric, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed))
                {
                    result.Height = parsed;
                    result.Quality = MapHeight(parsed);
                    result.QualityLabel = $"{parsed}p";
                }

                break;
            }

            // No pixel height present: legacy FanFilm scrapers still emit bare
            // "SD"/"HD" quality strings, which must map to a real tier rather than
            // being silently dropped as Unknown.
            if (result.Quality == Models.SourceQuality.Unknown)
            {
                if (upper.Contains("2160", StringComparison.Ordinal) || upper.Contains("4K", StringComparison.Ordinal))
                {
                    result.Quality = Models.SourceQuality.UHD4K;
                    result.QualityLabel = "4K";
                }
                else if (upper.Contains("1080", StringComparison.Ordinal))
                {
                    result.Quality = Models.SourceQuality.FullHD1080;
                    result.QualityLabel = "1080p";
                }
                else if (upper.Contains("720", StringComparison.Ordinal))
                {
                    result.Quality = Models.SourceQuality.HD720;
                    result.QualityLabel = "720p";
                }
                else if (upper.Contains("SD", StringComparison.Ordinal) || upper.Contains("576", StringComparison.Ordinal) || upper.Contains("480", StringComparison.Ordinal))
                {
                    result.Quality = Models.SourceQuality.SD;
                    result.QualityLabel = "SD";
                }
            }
        }

        foreach (var container in ContainerTokens)
        {
            if (ContainsToken(upper, container))
            {
                result.Container = container.ToLowerInvariant();
                break;
            }
        }

        foreach (var codec in CodecTokens)
        {
            if (ContainsToken(upper, codec))
            {
                result.Codec = codec;
                break;
            }
        }

        if (upper.Contains("HDR10+", StringComparison.Ordinal) || upper.Contains(".DV.", StringComparison.Ordinal))
        {
            result.IsDolbyVision = true;
        }

        if (upper.Contains("HDR", StringComparison.Ordinal))
        {
            result.IsHdr = true;
        }

        // Polish audio tags first: they carry the most specific information
        // (language + type) and must win over generic audio codecs.
        var polishAudio = PolishAudioRegex().Match(upper);
        if (polishAudio.Success)
        {
            var hasPolishMarker = polishAudio.Value.StartsWith("PL", StringComparison.OrdinalIgnoreCase);
            var audioType = polishAudio.Groups[1].Value;
            result.AudioTag = hasPolishMarker ? $"PL {audioType}" : audioType;
        }
        else
        {
            foreach (var audio in AudioTagTokens)
            {
                if (ContainsToken(upper, audio))
                {
                    result.AudioTag = audio;
                    break;
                }
            }
        }

        var yearMatch = YearRegex().Match(label);
        if (yearMatch.Success && int.TryParse(yearMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var year))
        {
            var maxYear = DateTime.UtcNow.Year + 5;
            if (year >= 1888 && year <= maxYear)
            {
                result.Year = year;
            }
        }

        var seMatch = SeasonEpisodeRegex().Match(label);
        if (seMatch.Success)
        {
            if (int.TryParse(seMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var season))
            {
                result.Season = season;
            }

            if (int.TryParse(seMatch.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var episode))
            {
                result.Episode = episode;
            }
        }

        return result;
    }

    /// <summary>Maps a legacy <c>"SD"</c>/<c>"HD"</c>/<c>"720p"</c> quality string used by Python scrapers.</summary>
    public static Models.SourceQuality FromLegacyQualityLabel(string? quality)
    {
        if (string.IsNullOrWhiteSpace(quality))
        {
            return Models.SourceQuality.Unknown;
        }

        var q = quality.Trim().ToUpperInvariant();
        if (q.Contains("2160") || q.Contains("4K") || q.Contains("UHD"))
        {
            return Models.SourceQuality.UHD4K;
        }

        if (q.Contains("1080"))
        {
            return Models.SourceQuality.FullHD1080;
        }

        if (q.Contains("720"))
        {
            return Models.SourceQuality.HD720;
        }

        if (q.Contains("480") || q.Contains("576") || q.Contains("SD"))
        {
            return Models.SourceQuality.SD;
        }

        return Models.SourceQuality.Unknown;
    }

    private static Models.SourceQuality MapHeight(int height) => height switch
    {
        >= 2160 => Models.SourceQuality.UHD4K,
        >= 1080 => Models.SourceQuality.FullHD1080,
        >= 720 => Models.SourceQuality.HD720,
        >= 480 => Models.SourceQuality.SD,
        _ => Models.SourceQuality.Unknown
    };

    /// <summary>Word-boundary-aware token match, so e.g. <c>MP4</c> inside <c>MP4STREAM</c> is not matched blindly.</summary>
    private static bool ContainsToken(string upper, string token)
    {
        var index = upper.IndexOf(token, StringComparison.Ordinal);
        if (index < 0)
        {
            return false;
        }

        var before = index == 0 ? ' ' : upper[index - 1];
        var afterIndex = index + token.Length;
        var after = afterIndex >= upper.Length ? ' ' : upper[afterIndex];

        return !char.IsLetterOrDigit(before) && !char.IsLetterOrDigit(after);
    }

    [GeneratedRegex(@"(\d{3,4})P\b", RegexOptions.Compiled)]
    private static partial Regex ResolutionRegex();

    [GeneratedRegex(@"\b(19\d{2}|20\d{2})\b", RegexOptions.Compiled)]
    private static partial Regex YearRegex();

    [GeneratedRegex(@"[Ss](\d{1,2})[\s._-]*[Ee](\d{1,3})", RegexOptions.Compiled)]
    private static partial Regex SeasonEpisodeRegex();
}

/// <summary>Structured outcome of <see cref="SourceQualityParser.Parse"/>.</summary>
public sealed class ParsedSourceQuality
{
    public string RawLabel { get; set; } = string.Empty;
    public int? Height { get; set; }
    public Models.SourceQuality Quality { get; set; } = Models.SourceQuality.Unknown;
    public string QualityLabel { get; set; } = "Auto";
    public string? Container { get; set; }
    public string? Codec { get; set; }
    public bool IsHdr { get; set; }
    public bool IsDolbyVision { get; set; }
    public string? AudioTag { get; set; }
    public int? Year { get; set; }
    public int? Season { get; set; }
    public int? Episode { get; set; }
}