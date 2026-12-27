using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using FanFilm.Core.Models;

namespace FanFilm.Metadata;

/// <summary>
/// Migrated from script.module.ptw/lib/ptw/libraries/anilist.py.
/// Uses the official keyless public AniList GraphQL API (https://graphql.anilist.co).
/// </summary>
public sealed partial class AniListClient
{
    private const string Endpoint = "https://graphql.anilist.co";
    private readonly HttpClient _http;

    public AniListClient(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    public async Task<CatalogPage> SearchAnimeAsync(string query, int page = 1, int perPage = 20, CancellationToken ct = default)
    {
        var gql = """
        query ($search: String, $page: Int, $perPage: Int) {
          Page(page: $page, perPage: $perPage) {
            pageInfo { currentPage lastPage total }
            media(search: $search, type: ANIME, sort: POPULARITY_DESC) {
              id title { romaji english native } description(asHtml: false)
              seasonYear episodes averageScore genres status
              coverImage { large } bannerImage
            }
          }
        }
        """;

        return await ExecutePageQueryAsync(gql, new { search = query, page = Math.Max(1, page), perPage = Math.Clamp(perPage, 1, 50) }, "search:anilist", ct).ConfigureAwait(false);
    }

    public async Task<CatalogPage> GetTrendingAnimeAsync(int page = 1, int perPage = 20, CancellationToken ct = default)
    {
        var gql = """
        query ($page: Int, $perPage: Int) {
          Page(page: $page, perPage: $perPage) {
            pageInfo { currentPage lastPage total }
            media(type: ANIME, sort: TRENDING_DESC) {
              id title { romaji english native } description(asHtml: false)
              seasonYear episodes averageScore genres status
              coverImage { large } bannerImage
            }
          }
        }
        """;

        return await ExecutePageQueryAsync(gql, new { page = Math.Max(1, page), perPage = Math.Clamp(perPage, 1, 50) }, "trending:anime", ct).ConfigureAwait(false);
    }

    private async Task<CatalogPage> ExecutePageQueryAsync(string query, object variables, string categoryId, CancellationToken ct)
    {
        using var resp = await _http.PostAsJsonAsync(Endpoint, new { query, variables }, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
        {
            return new CatalogPage
            {
                CategoryId = categoryId,
                Source = "anilist",
                StatusMessage = $"AniList API returned HTTP {(int)resp.StatusCode}."
            };
        }

        var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        return ParseResponse(json, categoryId);
    }

    private static CatalogPage ParseResponse(string json, string categoryId)
    {
        var result = new CatalogPage { CategoryId = categoryId, Source = "anilist", Page = 1, TotalPages = 1 };
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("data", out var data) ||
            !data.TryGetProperty("Page", out var pageEl))
        {
            return result;
        }

        if (pageEl.TryGetProperty("pageInfo", out var pi) && pi.ValueKind == JsonValueKind.Object)
        {
            result.Page = GetInt(pi, "currentPage") ?? 1;
            result.TotalPages = GetInt(pi, "lastPage") ?? 1;
            result.TotalResults = GetInt(pi, "total") ?? 0;
        }

        if (!pageEl.TryGetProperty("media", out var mediaArr) || mediaArr.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var m in mediaArr.EnumerateArray())
        {
            var id = GetInt(m, "id")?.ToString() ?? string.Empty;
            var titleObj = m.TryGetProperty("title", out var t) ? t : default;
            var english = titleObj.ValueKind == JsonValueKind.Object ? GetString(titleObj, "english") : null;
            var romaji = titleObj.ValueKind == JsonValueKind.Object ? GetString(titleObj, "romaji") : null;
            var native = titleObj.ValueKind == JsonValueKind.Object ? GetString(titleObj, "native") : null;
            var score = GetInt(m, "averageScore");

            var item = new MediaItem
            {
                Id = $"anilist:anime:{id}",
                MediaType = MediaType.Series,
                Title = english ?? romaji ?? native ?? string.Empty,
                OriginalTitle = native ?? romaji,
                Overview = StripHtml(GetString(m, "description")),
                Year = GetInt(m, "seasonYear"),
                Rating = score.HasValue ? score.Value / 10.0 : null,
                Status = GetString(m, "status"),
                PosterUrl = m.TryGetProperty("coverImage", out var ci) && ci.ValueKind == JsonValueKind.Object ? GetString(ci, "large") : null,
                BackdropUrl = GetString(m, "bannerImage"),
                SourceCatalog = "anilist"
            };

            if (!string.IsNullOrWhiteSpace(romaji) && romaji != item.Title)
            {
                item.AlternateTitles.Add(romaji);
            }

            if (m.TryGetProperty("genres", out var genres) && genres.ValueKind == JsonValueKind.Array)
            {
                foreach (var g in genres.EnumerateArray())
                {
                    var name = g.GetString();
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        item.Genres.Add(name);
                    }
                }
            }

            result.Items.Add(item);
        }

        return result;
    }

    private static string? StripHtml(string? s) =>
        string.IsNullOrWhiteSpace(s) ? null : HtmlRegex().Replace(s, string.Empty).Trim();

    private static string? GetString(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int? GetInt(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    [GeneratedRegex("<[^>]+>", RegexOptions.Compiled)]
    private static partial Regex HtmlRegex();
}
