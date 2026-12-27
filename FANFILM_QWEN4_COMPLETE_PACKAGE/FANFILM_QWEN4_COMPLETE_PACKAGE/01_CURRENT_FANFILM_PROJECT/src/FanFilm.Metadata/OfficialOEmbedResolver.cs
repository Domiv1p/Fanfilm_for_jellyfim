using System.Text.Json;
using FanFilm.Core.Services;

namespace FanFilm.Metadata;

public sealed record OEmbedMetadata(
    string Provider,
    string CanonicalUrl,
    string Title,
    string? AuthorName,
    string? ThumbnailUrl,
    int? Width,
    int? Height,
    string? Html);

/// <summary>
/// Lawful public oEmbed metadata resolver separated out during the second-pass audit
/// of legacy resolvers (vimeo.py, dailymotion.py, youtubedl.py).
/// Uses ONLY official keyless public oEmbed endpoints — zero HTML scraping, zero anti-bot bypass.
/// </summary>
public sealed class OfficialOEmbedResolver
{
    private readonly HttpClient _http;

    public OfficialOEmbedResolver(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    public static (string? Provider, string? Endpoint) GetOEmbedEndpoint(string? url)
    {
        if (string.IsNullOrWhiteSpace(url) || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            return (null, null);
        }

        if (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
        {
            return (null, null);
        }

        var host = uri.DnsSafeHost.ToLowerInvariant();
        if (host == "vimeo.com" || host.EndsWith(".vimeo.com", StringComparison.Ordinal))
        {
            return ("vimeo", $"https://vimeo.com/api/oembed.json?url={Uri.EscapeDataString(uri.ToString())}");
        }

        if (host == "dailymotion.com" || host.EndsWith(".dailymotion.com", StringComparison.Ordinal) || host == "dai.ly")
        {
            return ("dailymotion", $"https://www.dailymotion.com/services/oembed?url={Uri.EscapeDataString(uri.ToString())}");
        }

        if (host == "youtube.com" || host.EndsWith(".youtube.com", StringComparison.Ordinal) || host == "youtu.be")
        {
            return ("youtube", $"https://www.youtube.com/oembed?format=json&url={Uri.EscapeDataString(uri.ToString())}");
        }

        return (null, null);
    }

    public async Task<OEmbedMetadata?> ResolveAsync(string url, CancellationToken ct = default)
    {
        var (provider, endpoint) = GetOEmbedEndpoint(url);
        if (provider is null || endpoint is null)
        {
            return null;
        }

        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, endpoint, maxRetries: 1, cancellationToken: ct).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var title = GetString(root, "title");
        if (string.IsNullOrWhiteSpace(title))
        {
            return null;
        }

        return new OEmbedMetadata(
            Provider: provider,
            CanonicalUrl: url.Trim(),
            Title: title,
            AuthorName: GetString(root, "author_name"),
            ThumbnailUrl: GetString(root, "thumbnail_url"),
            Width: GetInt(root, "width"),
            Height: GetInt(root, "height"),
            Html: GetString(root, "html"));
    }

    private static string? GetString(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int? GetInt(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;
}
