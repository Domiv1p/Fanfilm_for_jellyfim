using System.Text.Json;
using FanFilm.Core.Models;
using FanFilm.Core.Services;

namespace FanFilm.Metadata;

/// <summary>
/// TMDb v3 REST API client. Never embeds private keys; requires user-supplied API key.
/// </summary>
public sealed class TmdbClient
{
    private const string BaseUrl = "https://api.themoviedb.org/3";
    private const string ImageBasePoster = "https://image.tmdb.org/t/p/w500";
    private const string ImageBaseBackdrop = "https://image.tmdb.org/t/p/w1280";

    private readonly HttpClient _http;

    public TmdbClient(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    public async Task<CatalogPage?> SearchAsync(
        string apiKey,
        string query,
        MediaType? mediaType,
        int? year,
        string language,
        int page,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(query))
        {
            return null;
        }

        var endpoint = mediaType switch
        {
            MediaType.Movie => "search/movie",
            MediaType.Series => "search/tv",
            _ => "search/multi"
        };

        var url = $"{BaseUrl}/{endpoint}?api_key={Uri.EscapeDataString(apiKey)}&query={Uri.EscapeDataString(query)}&language={Uri.EscapeDataString(language)}&page={Math.Max(1, page)}&include_adult=false";
        if (year.HasValue)
        {
            url += mediaType == MediaType.Series
                ? $"&first_air_date_year={year.Value}"
                : $"&year={year.Value}";
        }

        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        return json is null ? null : ParseCatalogPage(json, mediaType, $"search:{endpoint}", page);
    }

    public async Task<CatalogPage?> GetCatalogAsync(
        string apiKey,
        string categoryId,
        MediaType mediaType,
        string language,
        string region,
        int page,
        int? genreId = null,
        int? year = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return null;
        }

        var tmdbType = mediaType == MediaType.Series ? "tv" : "movie";
        var path = categoryId.ToLowerInvariant() switch
        {
            "trending" => $"trending/{tmdbType}/week",
            "popular" => $"{tmdbType}/popular",
            "top_rated" or "toprated" => $"{tmdbType}/top_rated",
            "now_playing" or "nowplaying" => tmdbType == "movie" ? "movie/now_playing" : "tv/on_the_air",
            "upcoming" or "airing_today" => tmdbType == "movie" ? "movie/upcoming" : "tv/airing_today",
            "discover" => $"discover/{tmdbType}",
            _ => $"trending/{tmdbType}/week"
        };

        var url = $"{BaseUrl}/{path}?api_key={Uri.EscapeDataString(apiKey)}&language={Uri.EscapeDataString(language)}&region={Uri.EscapeDataString(region)}&page={Math.Max(1, page)}&include_adult=false";
        if (genreId.HasValue && path.StartsWith("discover/", StringComparison.Ordinal))
        {
            url += $"&with_genres={genreId.Value}";
        }

        if (year.HasValue && path.StartsWith("discover/", StringComparison.Ordinal))
        {
            url += tmdbType == "tv" ? $"&first_air_date_year={year.Value}" : $"&primary_release_year={year.Value}";
        }

        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        return json is null ? null : ParseCatalogPage(json, mediaType, categoryId, page);
    }

    public async Task<MediaItem?> GetDetailsAsync(
        string apiKey,
        string tmdbId,
        MediaType mediaType,
        string language,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(tmdbId))
        {
            return null;
        }

        var tmdbType = mediaType == MediaType.Series ? "tv" : "movie";
        var url = $"{BaseUrl}/{tmdbType}/{Uri.EscapeDataString(tmdbId)}?api_key={Uri.EscapeDataString(apiKey)}&language={Uri.EscapeDataString(language)}&append_to_response=credits,external_ids,videos";
        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        if (json is null)
        {
            return null;
        }

        using var doc = JsonDocument.Parse(json);
        return ParseDetailedItem(doc.RootElement, mediaType);
    }

    public async Task<List<SeasonInfo>> GetSeasonsAsync(string apiKey, string tmdbId, string language, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(tmdbId))
        {
            return [];
        }

        var url = $"{BaseUrl}/tv/{Uri.EscapeDataString(tmdbId)}?api_key={Uri.EscapeDataString(apiKey)}&language={Uri.EscapeDataString(language)}";
        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        if (json is null)
        {
            return [];
        }

        using var doc = JsonDocument.Parse(json);
        var result = new List<SeasonInfo>();
        if (!doc.RootElement.TryGetProperty("seasons", out var seasonsEl) || seasonsEl.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var s in seasonsEl.EnumerateArray())
        {
            result.Add(new SeasonInfo
            {
                SeasonNumber = GetInt(s, "season_number") ?? 0,
                Name = GetString(s, "name") ?? $"Season {GetInt(s, "season_number")}",
                Overview = GetString(s, "overview"),
                EpisodeCount = GetInt(s, "episode_count") ?? 0,
                AirDate = ParseDate(GetString(s, "air_date")),
                PosterUrl = CombineImage(ImageBasePoster, GetString(s, "poster_path"))
            });
        }

        return result;
    }

    public async Task<List<EpisodeInfo>> GetEpisodesAsync(string apiKey, string tmdbId, int seasonNumber, string language, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey) || string.IsNullOrWhiteSpace(tmdbId))
        {
            return [];
        }

        var url = $"{BaseUrl}/tv/{Uri.EscapeDataString(tmdbId)}/season/{seasonNumber}?api_key={Uri.EscapeDataString(apiKey)}&language={Uri.EscapeDataString(language)}";
        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        if (json is null)
        {
            return [];
        }

        using var doc = JsonDocument.Parse(json);
        var result = new List<EpisodeInfo>();
        if (!doc.RootElement.TryGetProperty("episodes", out var eps) || eps.ValueKind != JsonValueKind.Array)
        {
            return result;
        }

        foreach (var e in eps.EnumerateArray())
        {
            result.Add(new EpisodeInfo
            {
                SeasonNumber = GetInt(e, "season_number") ?? seasonNumber,
                EpisodeNumber = GetInt(e, "episode_number") ?? 0,
                Name = GetString(e, "name") ?? string.Empty,
                Overview = GetString(e, "overview"),
                AirDate = ParseDate(GetString(e, "air_date")),
                RuntimeMinutes = GetInt(e, "runtime"),
                Rating = GetDouble(e, "vote_average"),
                StillUrl = CombineImage(ImageBaseBackdrop, GetString(e, "still_path")),
                ExternalIds = new ExternalIds { TmdbId = GetInt(e, "id")?.ToString() }
            });
        }

        return result;
    }

    public async Task<List<(int Id, string Name)>> GetGenresAsync(string apiKey, MediaType mediaType, string language, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return [];
        }

        var tmdbType = mediaType == MediaType.Series ? "tv" : "movie";
        var url = $"{BaseUrl}/genre/{tmdbType}/list?api_key={Uri.EscapeDataString(apiKey)}&language={Uri.EscapeDataString(language)}";
        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        if (json is null)
        {
            return [];
        }

        using var doc = JsonDocument.Parse(json);
        var genres = new List<(int, string)>();
        if (doc.RootElement.TryGetProperty("genres", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var g in arr.EnumerateArray())
            {
                var id = GetInt(g, "id");
                var name = GetString(g, "name");
                if (id.HasValue && !string.IsNullOrWhiteSpace(name))
                {
                    genres.Add((id.Value, name));
                }
            }
        }

        return genres;
    }

    private static CatalogPage ParseCatalogPage(string json, MediaType? forcedType, string categoryId, int requestedPage)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var page = new CatalogPage
        {
            CategoryId = categoryId,
            Page = GetInt(root, "page") ?? requestedPage,
            TotalPages = GetInt(root, "total_pages") ?? 1,
            TotalResults = GetInt(root, "total_results") ?? 0,
            Source = "tmdb"
        };

        if (!root.TryGetProperty("results", out var results) || results.ValueKind != JsonValueKind.Array)
        {
            return page;
        }

        foreach (var el in results.EnumerateArray())
        {
            var detectedType = forcedType;
            if (!detectedType.HasValue)
            {
                var mt = GetString(el, "media_type");
                if (mt == "person")
                {
                    continue;
                }

                detectedType = mt == "tv" ? MediaType.Series : MediaType.Movie;
            }

            page.Items.Add(ParseSummaryItem(el, detectedType.Value));
        }

        return page;
    }

    private static MediaItem ParseSummaryItem(JsonElement el, MediaType type)
    {
        var id = GetInt(el, "id")?.ToString() ?? string.Empty;
        var title = type == MediaType.Series
            ? GetString(el, "name") ?? GetString(el, "title") ?? string.Empty
            : GetString(el, "title") ?? GetString(el, "name") ?? string.Empty;
        var origTitle = type == MediaType.Series
            ? GetString(el, "original_name")
            : GetString(el, "original_title");
        var dateStr = type == MediaType.Series
            ? GetString(el, "first_air_date")
            : GetString(el, "release_date");
        var date = ParseDate(dateStr);

        return new MediaItem
        {
            Id = $"tmdb:{(type == MediaType.Series ? "tv" : "movie")}:{id}",
            MediaType = type,
            Title = title,
            OriginalTitle = origTitle,
            Overview = GetString(el, "overview"),
            ReleaseDate = date,
            Year = date?.Year,
            Rating = GetDouble(el, "vote_average"),
            VoteCount = GetInt(el, "vote_count"),
            OriginalLanguage = GetString(el, "original_language"),
            PosterUrl = CombineImage(ImageBasePoster, GetString(el, "poster_path")),
            BackdropUrl = CombineImage(ImageBaseBackdrop, GetString(el, "backdrop_path")),
            ExternalIds = new ExternalIds { TmdbId = id },
            SourceCatalog = "tmdb"
        };
    }

    private static MediaItem ParseDetailedItem(JsonElement el, MediaType type)
    {
        var item = ParseSummaryItem(el, type);
        item.Status = GetString(el, "status");
        item.RuntimeMinutes = type == MediaType.Movie
            ? GetInt(el, "runtime")
            : (el.TryGetProperty("episode_run_time", out var ert) && ert.ValueKind == JsonValueKind.Array && ert.GetArrayLength() > 0
                ? ert[0].GetInt32()
                : null);

        if (el.TryGetProperty("genres", out var genres) && genres.ValueKind == JsonValueKind.Array)
        {
            foreach (var g in genres.EnumerateArray())
            {
                var name = GetString(g, "name");
                if (!string.IsNullOrWhiteSpace(name))
                {
                    item.Genres.Add(name);
                }
            }
        }

        if (el.TryGetProperty("external_ids", out var ext) && ext.ValueKind == JsonValueKind.Object)
        {
            item.ExternalIds.ImdbId = GetString(ext, "imdb_id") ?? item.ExternalIds.ImdbId;
            item.ExternalIds.TvdbId = GetInt(ext, "tvdb_id")?.ToString();
        }
        else
        {
            item.ExternalIds.ImdbId = GetString(el, "imdb_id");
        }

        if (el.TryGetProperty("credits", out var credits) && credits.ValueKind == JsonValueKind.Object)
        {
            if (credits.TryGetProperty("cast", out var cast) && cast.ValueKind == JsonValueKind.Array)
            {
                foreach (var c in cast.EnumerateArray().Take(15))
                {
                    var name = GetString(c, "name");
                    if (!string.IsNullOrWhiteSpace(name))
                    {
                        item.Credits.Add(new PersonCredit
                        {
                            Name = name,
                            Role = GetString(c, "character") ?? string.Empty,
                            Department = "Cast",
                            ImageUrl = CombineImage(ImageBasePoster, GetString(c, "profile_path"))
                        });
                    }
                }
            }
        }

        if (el.TryGetProperty("videos", out var videos) &&
            videos.ValueKind == JsonValueKind.Object &&
            videos.TryGetProperty("results", out var vResults) &&
            vResults.ValueKind == JsonValueKind.Array)
        {
            foreach (var v in vResults.EnumerateArray())
            {
                if (GetString(v, "site") == "YouTube" && GetString(v, "type") == "Trailer")
                {
                    var key = GetString(v, "key");
                    if (!string.IsNullOrWhiteSpace(key))
                    {
                        item.TrailerUrl = $"https://www.youtube.com/watch?v={key}";
                        break;
                    }
                }
            }
        }

        return item;
    }

    private static string? CombineImage(string baseUrl, string? path) =>
        string.IsNullOrWhiteSpace(path) ? null : $"{baseUrl}{path}";

    private static string? GetString(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int? GetInt(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static double? GetDouble(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d) ? d : null;

    private static DateOnly? ParseDate(string? s) =>
        !string.IsNullOrWhiteSpace(s) && DateOnly.TryParse(s, out var d) ? d : null;
}
