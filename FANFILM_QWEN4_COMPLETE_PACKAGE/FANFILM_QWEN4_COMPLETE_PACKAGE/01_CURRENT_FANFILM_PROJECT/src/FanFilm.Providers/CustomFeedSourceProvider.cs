using System.Diagnostics;
using System.Text.Json;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;

namespace FanFilm.Providers;

/// <summary>
/// Hardened JSON/M3U/M3U8 feed provider with SSRF protection (DNS/IP private range blocking,
/// redirect hop re-validation, response byte limits) and health reporting.
/// </summary>
public sealed class CustomFeedSourceProvider : ISourceProvider, IProviderHealthCheck
{
    private readonly HttpClient _http;
    private readonly CacheService _cache;
    private readonly Func<FanFilmSettings> _settingsAccessor;

    public CustomFeedSourceProvider(HttpClient http, CacheService cache, Func<FanFilmSettings> settingsAccessor)
    {
        _http = http;
        _cache = cache;
        _settingsAccessor = settingsAccessor;
    }

    public ProviderDescriptor Descriptor { get; } = new()
    {
        Id = "custom-feed",
        Name = "Custom Authorized Feed (JSON/M3U)",
        Language = "multi",
        Category = "custom",
        EnabledByDefault = true,
        IsActiveImplementation = true,
        IsDemo = false,
        SupportsMovies = true,
        SupportsSeries = true,
        RequiresAuth = false,
        OriginalSourceFile = "resources/lib/sources/pl/external.py (conceptual replacement)",
        MigrationStatus = ProviderMigrationStatus.FullyImplemented,
        Notes = "SSRF-hardened reader for user-configured authorized JSON or M3U/M3U8 HTTP(S) feeds."
    };

    public bool IsEnabled()
    {
        var s = _settingsAccessor();
        return s.EnableCustomFeedProvider && s.CustomFeedUrls.Count > 0;
    }

    public async Task<IReadOnlyList<SourceResult>> SearchAsync(SourceSearchRequest request, CancellationToken ct = default)
    {
        var settings = _settingsAccessor();
        var matches = new List<SourceResult>();
        var targetNorm = TitleNormalizer.NormalizeForMatch(request.Title);

        foreach (var feedUrl in settings.CustomFeedUrls)
        {
            if (string.IsNullOrWhiteSpace(feedUrl))
            {
                continue;
            }

            var feedEntries = await _cache.GetOrCreateAsync(
                $"feed:{feedUrl}",
                TimeSpan.FromMinutes(Math.Max(1, settings.SourceCacheMinutes)),
                token => LoadFeedAsync(feedUrl, settings, token),
                ct).ConfigureAwait(false);

            foreach (var entry in feedEntries)
            {
                var entryNorm = TitleNormalizer.NormalizeForMatch(entry.Title);
                if (!string.IsNullOrEmpty(targetNorm) && entryNorm.Contains(targetNorm, StringComparison.Ordinal))
                {
                    matches.Add(entry);
                }
            }
        }

        return matches;
    }

    public Task<PlaybackResolution?> ResolveAsync(SourceResult source, CancellationToken ct = default)
    {
        var settings = _settingsAccessor();
        if (!UrlSecurityValidator.IsPublicHttpUrl(source.Url, settings.AllowlistedFeedHosts, resolveDns: false, out _, out _))
        {
            return Task.FromResult<PlaybackResolution?>(null);
        }

        var isHls = source.Url.Contains(".m3u8", StringComparison.OrdinalIgnoreCase) || source.StreamType == "hls";
        return Task.FromResult<PlaybackResolution?>(new PlaybackResolution
        {
            SourceId = source.Id,
            ProviderId = Descriptor.Id,
            ResolvedUrl = source.Url,
            StreamType = isHls ? "hls" : "direct",
            Container = isHls ? "hls" : source.Container,
            MimeType = isHls ? "application/x-mpegURL" : "video/mp4",
            SupportsDirectPlay = true,
            SupportsDirectStream = true,
            Headers = source.Headers,
            Subtitles = source.Subtitles
        });
    }

    public Task<ProviderHealthReport> CheckHealthAsync(CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        var s = _settingsAccessor();
        if (!s.EnableCustomFeedProvider || s.CustomFeedUrls.Count == 0)
        {
            return Task.FromResult(new ProviderHealthReport(
                Descriptor.Id, Descriptor.Name, false, false, "unconfigured",
                "No custom feed URLs configured.", 0, DateTimeOffset.UtcNow));
        }

        var invalid = s.CustomFeedUrls.Where(u =>
            !UrlSecurityValidator.IsPublicHttpUrl(u, s.AllowlistedFeedHosts, resolveDns: false, out _, out _)).ToList();

        sw.Stop();
        if (invalid.Count > 0)
        {
            return Task.FromResult(new ProviderHealthReport(
                Descriptor.Id, Descriptor.Name, true, false, "degraded",
                $"{invalid.Count} feed URL(s) blocked by SSRF policy.", sw.ElapsedMilliseconds, DateTimeOffset.UtcNow));
        }

        return Task.FromResult(new ProviderHealthReport(
            Descriptor.Id, Descriptor.Name, true, true, "healthy",
            $"{s.CustomFeedUrls.Count} validated feed URL(s) configured.", sw.ElapsedMilliseconds, DateTimeOffset.UtcNow));
    }

    private async Task<List<SourceResult>> LoadFeedAsync(string feedUrl, FanFilmSettings settings, CancellationToken ct)
    {
        var body = await HttpRetryHelper.GetStringSafeWithRedirectsAsync(
            _http,
            feedUrl,
            settings.AllowlistedFeedHosts,
            Math.Clamp(settings.MaxFeedSizeBytes, 1024, 50 * 1024 * 1024),
            maxRedirects: 4,
            cancellationToken: ct).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(body))
        {
            return [];
        }

        var trimmed = body.TrimStart();
        return trimmed.StartsWith('[') || trimmed.StartsWith('{')
            ? ParseJsonFeed(body, settings)
            : ParseM3uFeed(body, settings);
    }

    private List<SourceResult> ParseJsonFeed(string json, FanFilmSettings settings)
    {
        var list = new List<SourceResult>();
        using var doc = JsonDocument.Parse(json);
        var arr = doc.RootElement.ValueKind == JsonValueKind.Array
            ? doc.RootElement
            : (doc.RootElement.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array ? items : default);

        if (arr.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        foreach (var el in arr.EnumerateArray())
        {
            var title = el.TryGetProperty("title", out var t) ? t.GetString() : null;
            var url = el.TryGetProperty("url", out var u) ? u.GetString() : null;
            if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(url))
            {
                continue;
            }

            if (!UrlSecurityValidator.IsPublicHttpUrl(url, settings.AllowlistedFeedHosts, resolveDns: false, out _, out _))
            {
                continue;
            }

            var isHls = url.Contains(".m3u8", StringComparison.OrdinalIgnoreCase);
            var qualityStr = el.TryGetProperty("quality", out var q) && q.ValueKind == JsonValueKind.String ? q.GetString() : null;
            list.Add(new SourceResult
            {
                ProviderId = Descriptor.Id,
                ProviderName = Descriptor.Name,
                Title = title,
                Url = url,
                StreamType = isHls ? "hls" : "direct",
                QualityLabel = qualityStr ?? "unknown",
                Quality = ParseQuality(qualityStr),
                Language = el.TryGetProperty("language", out var l) && l.ValueKind == JsonValueKind.String ? l.GetString() ?? "und" : "und",
                AudioLabel = el.TryGetProperty("audio", out var a) && a.ValueKind == JsonValueKind.String ? a.GetString() : null,
                Codec = el.TryGetProperty("codec", out var c) && c.ValueKind == JsonValueKind.String ? c.GetString() : null,
                Container = isHls ? "hls" : (el.TryGetProperty("container", out var ctEl) && ctEl.ValueKind == JsonValueKind.String ? ctEl.GetString() : null),
                IsDirectPlayable = true,
                IsDemo = false
            });
        }

        return list;
    }

    private List<SourceResult> ParseM3uFeed(string content, FanFilmSettings settings)
    {
        var list = new List<SourceResult>();
        string? pendingTitle = null;

        foreach (var rawLine in content.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.StartsWith("#EXTINF:", StringComparison.OrdinalIgnoreCase))
            {
                var commaIdx = line.LastIndexOf(',');
                pendingTitle = commaIdx >= 0 ? line[(commaIdx + 1)..].Trim() : "Stream";
            }
            else if (!line.StartsWith('#') &&
                     UrlSecurityValidator.IsPublicHttpUrl(line, settings.AllowlistedFeedHosts, resolveDns: false, out var uri, out _))
            {
                var isHls = line.Contains(".m3u8", StringComparison.OrdinalIgnoreCase);
                list.Add(new SourceResult
                {
                    ProviderId = Descriptor.Id,
                    ProviderName = Descriptor.Name,
                    Title = pendingTitle ?? uri!.Segments.LastOrDefault() ?? "Stream",
                    Url = line,
                    StreamType = isHls ? "hls" : "direct",
                    QualityLabel = "unknown",
                    Language = "und",
                    Container = isHls ? "hls" : null,
                    IsDirectPlayable = true,
                    IsDemo = false
                });
                pendingTitle = null;
            }
        }

        return list;
    }

    private static SourceQuality ParseQuality(string? label) => label?.ToLowerInvariant() switch
    {
        "2160p" or "4k" or "uhd" => SourceQuality.UHD4K,
        "1080p" or "fhd" => SourceQuality.FullHD1080,
        "720p" or "hd" => SourceQuality.HD720,
        "480p" or "sd" => SourceQuality.SD,
        _ => SourceQuality.Unknown
    };
}
