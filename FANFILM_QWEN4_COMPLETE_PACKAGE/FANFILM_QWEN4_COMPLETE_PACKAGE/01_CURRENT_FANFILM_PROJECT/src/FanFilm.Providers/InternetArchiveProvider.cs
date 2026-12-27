using System.Diagnostics;
using System.Text.Json;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;

namespace FanFilm.Providers;

/// <summary>
/// Legitimate, keyless public-domain movie catalog & source provider backed by
/// the Internet Archive (https://archive.org) Feature Films collection (22,000+ movies).
/// </summary>
public sealed class InternetArchiveProvider : ISourceProvider, IProviderHealthCheck
{
    private const string SearchBase = "https://archive.org/advancedsearch.php";
    private const string MetadataBase = "https://archive.org/metadata";
    private const string DownloadBase = "https://archive.org/download";

    private readonly HttpClient _http;
    private readonly CacheService _cache;
    private readonly Func<FanFilmSettings> _settingsAccessor;

    public InternetArchiveProvider(HttpClient http, CacheService cache, Func<FanFilmSettings> settingsAccessor)
    {
        _http = http;
        _cache = cache;
        _settingsAccessor = settingsAccessor;
    }

    public ProviderDescriptor Descriptor { get; } = new()
    {
        Id = "internet-archive",
        Name = "Internet Archive (Public Domain)",
        Language = "en",
        Category = "public-domain",
        EnabledByDefault = true,
        IsActiveImplementation = true,
        IsDemo = false,
        SupportsMovies = true,
        SupportsSeries = false,
        RequiresAuth = false,
        MigrationStatus = ProviderMigrationStatus.FullyImplemented,
        Notes = "Real keyless public-domain movie catalog and MP4 stream provider via archive.org API."
    };

    public bool IsEnabled() => _settingsAccessor().EnableInternetArchiveProvider;

    public async Task<CatalogPage> BrowseMoviesAsync(string? query = null, int page = 1, int pageSize = 20, string sort = "downloads desc", CancellationToken ct = default)
    {
        var safePage = Math.Max(1, page);
        var rows = Math.Clamp(pageSize, 1, 50);
        var qExpr = string.IsNullOrWhiteSpace(query)
            ? "mediatype:movies AND collection:feature_films AND format:MPEG4"
            : $"mediatype:movies AND collection:feature_films AND format:MPEG4 AND title:({EscapeLucene(query)})";

        var url = $"{SearchBase}?q={Uri.EscapeDataString(qExpr)}&fl[]=identifier,title,year,description,downloads&sort[]={Uri.EscapeDataString(sort)}&rows={rows}&page={safePage}&output=json";
        var cacheKey = $"ia:browse:{safePage}:{rows}:{sort}:{TitleNormalizer.NormalizeForMatch(query)}";
        var ttl = TimeSpan.FromMinutes(Math.Max(5, _settingsAccessor().CatalogCacheMinutes));

        return await _cache.GetOrCreateAsync(cacheKey, ttl, async token =>
        {
            var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: token).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new CatalogPage
                {
                    CategoryId = "public_domain",
                    Page = safePage,
                    TotalPages = 1,
                    TotalResults = 0,
                    Source = "internet-archive",
                    StatusMessage = "Internet Archive returned an empty response."
                };
            }

            return ParseSearchResponse(json, safePage, rows);
        }, ct).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<SourceResult>> SearchAsync(SourceSearchRequest request, CancellationToken ct = default)
    {
        if (request.MediaType != MediaType.Movie || string.IsNullOrWhiteSpace(request.Title))
        {
            return [];
        }

        var page = await BrowseMoviesAsync(request.Title, page: 1, pageSize: 5, ct: ct).ConfigureAwait(false);
        var results = new List<SourceResult>();

        foreach (var item in page.Items)
        {
            var identifier = item.Id.StartsWith("ia:", StringComparison.OrdinalIgnoreCase)
                ? item.Id[3..]
                : item.Id;

            if (request.Year.HasValue && item.Year.HasValue && Math.Abs(request.Year.Value - item.Year.Value) > 1)
            {
                continue;
            }

            var resolved = await ResolveIdentifierFileAsync(identifier, item.Title, ct).ConfigureAwait(false);
            if (resolved is not null)
            {
                results.Add(resolved);
            }
        }

        return results;
    }

    public async Task<PlaybackResolution?> ResolveAsync(SourceResult source, CancellationToken ct = default)
    {
        var url = source.Url;
        if (url.StartsWith("ia://", StringComparison.OrdinalIgnoreCase))
        {
            var id = url[5..];
            var found = await ResolveIdentifierFileAsync(id, source.Title, ct).ConfigureAwait(false);
            if (found is null)
            {
                return null;
            }

            url = found.Url;
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return null;
        }

        return new PlaybackResolution
        {
            SourceId = source.Id,
            ProviderId = Descriptor.Id,
            ResolvedUrl = url,
            StreamType = "direct",
            Container = source.Container ?? "mp4",
            MimeType = "video/mp4",
            SupportsDirectPlay = true,
            SupportsDirectStream = true,
            Subtitles = source.Subtitles
        };
    }

    public async Task<ProviderHealthReport> CheckHealthAsync(CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        if (!IsEnabled())
        {
            return new ProviderHealthReport(Descriptor.Id, Descriptor.Name, false, false, "disabled", "Disabled in configuration.", 0, DateTimeOffset.UtcNow);
        }

        try
        {
            var url = $"{SearchBase}?q=mediatype:movies+AND+collection:feature_films&rows=1&output=json";
            var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, maxRetries: 1, cancellationToken: ct).ConfigureAwait(false);
            sw.Stop();
            var ok = !string.IsNullOrWhiteSpace(json) && json.Contains("\"numFound\"", StringComparison.Ordinal);
            return new ProviderHealthReport(
                Descriptor.Id,
                Descriptor.Name,
                true,
                ok,
                ok ? "healthy" : "degraded",
                ok ? "Internet Archive API reachable." : "Unexpected response from Internet Archive API.",
                sw.ElapsedMilliseconds,
                DateTimeOffset.UtcNow);
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ProviderHealthReport(Descriptor.Id, Descriptor.Name, true, false, "unhealthy", ex.Message, sw.ElapsedMilliseconds, DateTimeOffset.UtcNow);
        }
    }

    private async Task<SourceResult?> ResolveIdentifierFileAsync(string identifier, string title, CancellationToken ct)
    {
        var cacheKey = $"ia:meta:{identifier}";
        return await _cache.GetOrCreateAsync(cacheKey, TimeSpan.FromMinutes(60), async token =>
        {
            var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, $"{MetadataBase}/{Uri.EscapeDataString(identifier)}", maxRetries: 1, cancellationToken: token).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(json))
            {
                return null;
            }

            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("files", out var files) || files.ValueKind != JsonValueKind.Array)
            {
                return null;
            }

            string? bestFile = null;
            long? bestSize = null;
            var subtitles = new List<SubtitleTrack>();

            foreach (var f in files.EnumerateArray())
            {
                var name = f.TryGetProperty("name", out var n) ? n.GetString() : null;
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                if (name.EndsWith(".srt", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".vtt", StringComparison.OrdinalIgnoreCase))
                {
                    subtitles.Add(new SubtitleTrack
                    {
                        Language = "und",
                        Label = Path.GetFileName(name),
                        Format = name.EndsWith(".vtt", StringComparison.OrdinalIgnoreCase) ? "vtt" : "srt",
                        Url = $"{DownloadBase}/{Uri.EscapeDataString(identifier)}/{Uri.EscapeDataString(name)}"
                    });
                    continue;
                }

                if (!name.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                long? size = null;
                if (f.TryGetProperty("size", out var sz) && sz.ValueKind == JsonValueKind.String && long.TryParse(sz.GetString(), out var parsed))
                {
                    size = parsed;
                }

                if (bestFile is null || (size ?? 0) > (bestSize ?? 0))
                {
                    bestFile = name;
                    bestSize = size;
                }
            }

            if (bestFile is null)
            {
                return null;
            }

            return new SourceResult
            {
                Id = $"ia-src-{identifier}",
                ProviderId = Descriptor.Id,
                ProviderName = Descriptor.Name,
                Title = $"{title} ({bestFile})",
                Url = $"{DownloadBase}/{Uri.EscapeDataString(identifier)}/{Uri.EscapeDataString(bestFile)}",
                StreamType = "direct",
                Quality = SourceQuality.Unknown,
                QualityLabel = "Archive MP4",
                Language = "en",
                Container = "mp4",
                Codec = null, // Never fabricated unless reported by metadata
                FileSizeBytes = bestSize,
                IsDirectPlayable = true,
                RequiresAuth = false,
                IsDemo = false,
                AvailabilityStatus = "available",
                CheckedAtUtc = DateTimeOffset.UtcNow,
                Subtitles = subtitles
            };
        }, ct).ConfigureAwait(false);
    }

    private static CatalogPage ParseSearchResponse(string json, int page, int rows)
    {
        using var doc = JsonDocument.Parse(json);
        var resp = doc.RootElement.TryGetProperty("response", out var r) ? r : default;
        var total = resp.ValueKind == JsonValueKind.Object && resp.TryGetProperty("numFound", out var nf) && nf.ValueKind == JsonValueKind.Number
            ? nf.GetInt32()
            : 0;

        var result = new CatalogPage
        {
            CategoryId = "public_domain",
            Page = page,
            TotalResults = total,
            TotalPages = Math.Max(1, (int)Math.Ceiling(total / (double)rows)),
            Source = "internet-archive",
            ContainsDemoData = false
        };

        if (resp.ValueKind != JsonValueKind.Object || !resp.TryGetProperty("docs", out var docs) || docs.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var d in docs.EnumerateArray())
        {
            var id = d.TryGetProperty("identifier", out var idEl) ? idEl.GetString() : null;
            var title = d.TryGetProperty("title", out var tEl) ? tEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(title))
            {
                continue;
            }

            int? year = null;
            if (d.TryGetProperty("year", out var yEl))
            {
                if (yEl.ValueKind == JsonValueKind.Number && yEl.TryGetInt32(out var yi))
                {
                    year = yi;
                }
                else if (yEl.ValueKind == JsonValueKind.String && int.TryParse(yEl.GetString(), out var ys))
                {
                    year = ys;
                }
            }

            string? overview = null;
            if (d.TryGetProperty("description", out var descEl))
            {
                overview = descEl.ValueKind == JsonValueKind.String
                    ? descEl.GetString()
                    : (descEl.ValueKind == JsonValueKind.Array && descEl.GetArrayLength() > 0 ? descEl[0].GetString() : null);
            }

            result.Items.Add(new MediaItem
            {
                Id = $"ia:{id}",
                MediaType = MediaType.Movie,
                Title = title,
                Year = year,
                Overview = overview,
                PosterUrl = $"https://archive.org/services/img/{Uri.EscapeDataString(id)}",
                Genres = ["Public Domain"],
                IsDemo = false,
                SourceCatalog = "internet-archive"
            });
        }

        return result;
    }

    private static string EscapeLucene(string input)
    {
        var chars = input.Where(c => char.IsLetterOrDigit(c) || char.IsWhiteSpace(c) || c == '-').ToArray();
        return new string(chars).Trim();
    }
}
