namespace FanFilm.Metadata;

/// <summary>
/// Migrated from script.module.ptw/lib/ptw/libraries/trailer.py, youtube.py, and youtube_search.py.
/// Produces clean trailer URLs without Kodi plugin.video.youtube or HTML scraping.
/// </summary>
public static class TrailerService
{
    public static string? NormalizeYouTubeTrailerUrl(string? keyOrUrl)
    {
        if (string.IsNullOrWhiteSpace(keyOrUrl))
        {
            return null;
        }

        var value = keyOrUrl.Trim();
        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            if (uri.Host.EndsWith("youtube.com", StringComparison.OrdinalIgnoreCase) ||
                uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase))
            {
                return uri.ToString();
            }

            return null;
        }

        // Treat as raw YouTube video ID only if safe alphanumeric/_/-
        if (value.Length is >= 6 and <= 20 && value.All(c => char.IsLetterOrDigit(c) || c == '_' || c == '-'))
        {
            return $"https://www.youtube.com/watch?v={value}";
        }

        return null;
    }

    public static string BuildTrailerSearchUrl(string title, int? year = null)
    {
        var q = year.HasValue ? $"{title} {year.Value} trailer" : $"{title} trailer";
        return $"https://www.youtube.com/results?search_query={Uri.EscapeDataString(q.Trim())}";
    }
}
