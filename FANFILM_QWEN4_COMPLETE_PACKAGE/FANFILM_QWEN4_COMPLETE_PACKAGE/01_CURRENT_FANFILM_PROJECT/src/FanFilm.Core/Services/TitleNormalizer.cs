using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace FanFilm.Core.Services;

/// <summary>
/// Normalizes movie/series titles for matching, deduplication, and search queries.
/// Inspired by FanFilm/PTW cleantitle.py with full Unicode/Polish diacritic support.
/// </summary>
public static partial class TitleNormalizer
{
    private static readonly Dictionary<char, char> SpecialLatinMap = new()
    {
        ['ł'] = 'l', ['Ł'] = 'L',
        ['ø'] = 'o', ['Ø'] = 'O',
        ['ß'] = 's',
        ['đ'] = 'd', ['Đ'] = 'D'
    };

    public static string NormalizeForMatch(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var replaced = new StringBuilder(input.Length);
        foreach (var ch in input.Trim())
        {
            replaced.Append(SpecialLatinMap.TryGetValue(ch, out var mapped) ? mapped : ch);
        }

        var decomposed = replaced.ToString().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(ch);
            }
        }

        var lower = sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
        lower = lower.Replace("&", " and ", StringComparison.Ordinal);
        lower = NonAlnumRegex().Replace(lower, " ");
        lower = MultiSpaceRegex().Replace(lower, " ").Trim();
        return lower;
    }

    public static string NormalizeForQuery(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        return MultiSpaceRegex().Replace(input.Trim(), " ");
    }

    public static string SanitizeFileName(string? input, string fallback = "item")
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return fallback;
        }

        var invalid = Path.GetInvalidFileNameChars();
        var sb = new StringBuilder(input.Length);
        foreach (var ch in input.Trim())
        {
            if (invalid.Contains(ch))
            {
                sb.Append('_');
            }
            else
            {
                sb.Append(ch);
            }
        }

        var cleaned = MultiSpaceRegex().Replace(sb.ToString(), " ").Trim().TrimEnd('.');
        return string.IsNullOrWhiteSpace(cleaned) ? fallback : cleaned;
    }

    public static bool TitlesMatch(string? a, string? b, IEnumerable<string>? alternateTitles = null)
    {
        var normA = NormalizeForMatch(a);
        if (string.IsNullOrEmpty(normA))
        {
            return false;
        }

        if (normA == NormalizeForMatch(b))
        {
            return true;
        }

        if (alternateTitles is not null)
        {
            foreach (var alt in alternateTitles)
            {
                if (normA == NormalizeForMatch(alt))
                {
                    return true;
                }
            }
        }

        return false;
    }

    public static (int? Season, int? Episode) ExtractSeasonEpisode(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return (null, null);
        }

        var match = SeasonEpisodeRegex().Match(input);
        if (match.Success &&
            int.TryParse(match.Groups[1].Value, out var season) &&
            int.TryParse(match.Groups[2].Value, out var episode))
        {
            return (season, episode);
        }

        return (null, null);
    }

    public static int? ExtractYear(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return null;
        }

        var match = YearRegex().Match(input);
        if (match.Success && int.TryParse(match.Groups[1].Value, out var year))
        {
            if (year >= 1888 && year <= DateTime.UtcNow.Year + 5)
            {
                return year;
            }
        }

        return null;
    }

    public static string BuildDeduplicationKey(string title, int? year, Models.MediaType type)
    {
        return $"{type}:{NormalizeForMatch(title)}:{year?.ToString(CultureInfo.InvariantCulture) ?? "na"}";
    }

    [GeneratedRegex(@"[^a-z0-9\s]+", RegexOptions.Compiled)]
    private static partial Regex NonAlnumRegex();

    [GeneratedRegex(@"\s+", RegexOptions.Compiled)]
    private static partial Regex MultiSpaceRegex();

    [GeneratedRegex(@"[sS](\d{1,2})[\s._-]*[eE](\d{1,3})", RegexOptions.Compiled)]
    private static partial Regex SeasonEpisodeRegex();

    [GeneratedRegex(@"\b((?:19|20)\d{2})\b", RegexOptions.Compiled)]
    private static partial Regex YearRegex();
}
