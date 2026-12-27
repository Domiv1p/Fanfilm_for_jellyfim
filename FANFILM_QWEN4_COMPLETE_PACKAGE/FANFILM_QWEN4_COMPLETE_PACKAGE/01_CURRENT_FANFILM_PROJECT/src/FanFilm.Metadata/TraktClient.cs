using System.Text.Json;
using FanFilm.Core.Models;
using FanFilm.Core.Services;

namespace FanFilm.Metadata;

/// <summary>
/// Trakt API client (v2). Requires user-supplied Client ID (never embedded).
/// </summary>
public sealed class TraktClient
{
    private const string BaseUrl = "https://api.trakt.tv";
    private readonly HttpClient _http;

    public TraktClient(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    public async Task<CatalogPage?> GetListAsync(
        string clientId,
        string listType,
        MediaType mediaType,
        int page,
        int limit = 20,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return null;
        }

        var traktType = mediaType == MediaType.Series ? "shows" : "movies";
        var path = listType.ToLowerInvariant() switch
        {
            "trending" => $"{traktType}/trending",
            "popular" => $"{traktType}/popular",
            "watched" => $"{traktType}/watched/weekly",
            "anticipated" => $"{traktType}/anticipated",
            _ => $"{traktType}/trending"
        };

        var url = $"{BaseUrl}/{path}?page={Math.Max(1, page)}&limit={Math.Clamp(limit, 1, 50)}&extended=full";
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Add("trakt-api-version", "2");
        req.Headers.Add("trakt-api-key", clientId);

        using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
        {
            return null;
        }

        var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        var result = new CatalogPage
        {
            CategoryId = listType,
            Page = page,
            TotalPages = 10,
            Source = "trakt"
        };

        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var entry in doc.RootElement.EnumerateArray())
        {
            var obj = entry;
            if (entry.TryGetProperty("movie", out var m))
            {
                obj = m;
            }
            else if (entry.TryGetProperty("show", out var s))
            {
                obj = s;
            }

            var ids = obj.TryGetProperty("ids", out var idsEl) ? idsEl : default;
            var traktId = ids.ValueKind == JsonValueKind.Object && ids.TryGetProperty("trakt", out var tid) ? tid.GetInt32().ToString() : null;
            var tmdbId = ids.ValueKind == JsonValueKind.Object && ids.TryGetProperty("tmdb", out var tmid) && tmid.ValueKind == JsonValueKind.Number ? tmid.GetInt32().ToString() : null;
            var imdbId = ids.ValueKind == JsonValueKind.Object && ids.TryGetProperty("imdb", out var iid) && iid.ValueKind == JsonValueKind.String ? iid.GetString() : null;

            result.Items.Add(new MediaItem
            {
                Id = tmdbId is not null
                    ? $"tmdb:{(mediaType == MediaType.Series ? "tv" : "movie")}:{tmdbId}"
                    : $"trakt:{(mediaType == MediaType.Series ? "tv" : "movie")}:{traktId}",
                MediaType = mediaType,
                Title = obj.TryGetProperty("title", out var t) ? t.GetString() ?? string.Empty : string.Empty,
                Year = obj.TryGetProperty("year", out var y) && y.ValueKind == JsonValueKind.Number ? y.GetInt32() : null,
                Overview = obj.TryGetProperty("overview", out var ov) ? ov.GetString() : null,
                Rating = obj.TryGetProperty("rating", out var r) && r.ValueKind == JsonValueKind.Number ? r.GetDouble() : null,
                ExternalIds = new ExternalIds
                {
                    TraktId = traktId,
                    TmdbId = tmdbId,
                    ImdbId = imdbId
                },
                SourceCatalog = "trakt"
            });
        }

        result.TotalResults = result.Items.Count;
        return result;
    }
}
