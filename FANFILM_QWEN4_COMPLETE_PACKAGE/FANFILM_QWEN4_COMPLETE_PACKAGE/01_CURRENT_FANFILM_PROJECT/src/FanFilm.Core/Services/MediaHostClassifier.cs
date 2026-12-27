namespace FanFilm.Core.Services;

public enum MediaUrlCategory
{
    Invalid,
    DirectMedia,
    HlsManifest,
    OfficialOEmbed,
    InternetArchive,
    LegacyUnsupportedHost,
    UnknownHttp
}

public sealed record ClassifiedMediaUrl(
    MediaUrlCategory Category,
    string? Host,
    bool SupportsDirectPlayback,
    bool SupportsOfficialOEmbed,
    string Reason);

/// <summary>
/// Lawful URL classification extracted conceptually from legacy urlresolver patterns.
/// Identifies direct media, HLS manifests, official oEmbed hosts, and Internet Archive
/// without scraping or anti-bot bypass.
/// </summary>
public static class MediaHostClassifier
{
    private static readonly string[] DirectExtensions = [".mp4", ".mkv", ".webm", ".mov", ".m4v", ".avi", ".ts"];
    private static readonly string[] OEmbedHosts = ["vimeo.com", "dailymotion.com", "dai.ly", "youtube.com", "youtu.be"];

    public static ClassifiedMediaUrl Classify(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            return new ClassifiedMediaUrl(MediaUrlCategory.Invalid, null, false, false, "Malformed or empty URL.");
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return new ClassifiedMediaUrl(MediaUrlCategory.Invalid, uri.Host, false, false, $"Unsupported scheme '{uri.Scheme}'.");
        }

        var host = uri.DnsSafeHost.ToLowerInvariant();
        var path = uri.AbsolutePath.ToLowerInvariant();

        if (path.EndsWith(".m3u8", StringComparison.Ordinal))
        {
            return new ClassifiedMediaUrl(MediaUrlCategory.HlsManifest, host, true, false, "HLS manifest URL.");
        }

        if (host == "archive.org" || host.EndsWith(".archive.org", StringComparison.Ordinal))
        {
            return new ClassifiedMediaUrl(MediaUrlCategory.InternetArchive, host, path.EndsWith(".mp4", StringComparison.Ordinal), false, "Internet Archive public resource.");
        }

        if (OEmbedHosts.Any(h => host == h || host.EndsWith("." + h, StringComparison.Ordinal)))
        {
            return new ClassifiedMediaUrl(MediaUrlCategory.OfficialOEmbed, host, false, true, "Official keyless oEmbed metadata supported.");
        }

        if (DirectExtensions.Any(ext => path.EndsWith(ext, StringComparison.Ordinal)))
        {
            return new ClassifiedMediaUrl(MediaUrlCategory.DirectMedia, host, true, false, "Direct media file URL.");
        }

        return new ClassifiedMediaUrl(MediaUrlCategory.UnknownHttp, host, false, false, "HTTP(S) URL without direct media extension or official oEmbed support.");
    }
}
