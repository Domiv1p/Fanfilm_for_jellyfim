using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;

namespace FanFilm.Metadata;

/// <summary>
/// Unified metadata orchestrator with TTL caching, singleflight deduplication,
/// honest missing-key status messages, and keyless TVMaze integration.
/// </summary>
public sealed class MetadataService
{
    private readonly TmdbClient _tmdb;
    private readonly TvMazeClient _tvMaze;
    private readonly TraktClient _trakt;
    private readonly CacheService _cache;
    private readonly Func<FanFilmSettings> _settingsAccessor;

    public MetadataService(
        TmdbClient tmdb,
        TvMazeClient tvMaze,
        TraktClient trakt,
        CacheService cache,
        Func<FanFilmSettings> settingsAccessor)
    {
        _tmdb = tmdb;
        _tvMaze = tvMaze;
        _trakt = trakt;
        _cache = cache;
        _settingsAccessor = settingsAccessor;
    }

    public async Task<CatalogPage> SearchAsync(SearchQuery query, CancellationToken ct = default)
    {
        var settings = _settingsAccessor();
        var ttl = TimeSpan.FromMinutes(Math.Max(0, settings.SearchCacheMinutes));
        var cacheKey = $"meta:search:{query.MediaType}:{query.Year}:{query.Page}:{TitleNormalizer.NormalizeForMatch(query.Query)}";

        return await _cache.GetOrCreateAsync(cacheKey, ttl, async token =>
        {
            if (!string.IsNullOrWhiteSpace(settings.TmdbApiKey))
            {
                var tmdbPage = await _tmdb.SearchAsync(
                    settings.TmdbApiKey,
                    query.Query,
                    query.MediaType,
                    query.Year,
                    query.Language ?? settings.MetadataLanguage,
                    query.Page,
                    token).ConfigureAwait(false);
                if (tmdbPage is not null && tmdbPage.Items.Count > 0)
                {
                    return tmdbPage;
                }
            }

            if (query.MediaType is null or MediaType.Series)
            {
                var shows = await _tvMaze.SearchShowsAsync(query.Query, token).ConfigureAwait(false);
                if (query.Year.HasValue)
                {
                    shows = shows.Where(s => s.Year == query.Year.Value).ToList();
                }

                return new CatalogPage
                {
                    CategoryId = "search:tvmaze",
                    Page = 1,
                    TotalPages = 1,
                    TotalResults = shows.Count,
                    Source = "tvmaze",
                    Items = shows
                };
            }

            return new CatalogPage
            {
                CategoryId = "search:empty",
                Page = query.Page,
                TotalPages = 1,
                TotalResults = 0,
                Source = string.IsNullOrWhiteSpace(settings.TmdbApiKey) ? "missing-api-key" : "tmdb",
                StatusMessage = string.IsNullOrWhiteSpace(settings.TmdbApiKey)
                    ? "TMDb API key is not configured. Configure it in FanFilm Settings for full movie metadata search, or browse the keyless Public Domain (Internet Archive) catalog."
                    : "No matching movies found."
            };
        }, ct).ConfigureAwait(false);
    }

    public async Task<CatalogPage> GetCatalogAsync(
        string categoryId,
        MediaType mediaType,
        int page = 1,
        int? genreId = null,
        int? year = null,
        CancellationToken ct = default)
    {
        var settings = _settingsAccessor();
        var ttl = TimeSpan.FromMinutes(Math.Max(0, settings.CatalogCacheMinutes));
        var cacheKey = $"meta:cat:{categoryId}:{mediaType}:{page}:{genreId}:{year}:{settings.MetadataLanguage}";

        return await _cache.GetOrCreateAsync(cacheKey, ttl, async token =>
        {
            if (mediaType == MediaType.Series &&
                string.Equals(categoryId, "airing_today", StringComparison.OrdinalIgnoreCase) &&
                string.IsNullOrWhiteSpace(settings.TmdbApiKey))
            {
                return await _tvMaze.GetScheduleAsync(settings.Region == "PL" ? "US" : settings.Region, ct: token).ConfigureAwait(false);
            }

            if (!string.IsNullOrWhiteSpace(settings.TmdbApiKey))
            {
                var tmdbPage = await _tmdb.GetCatalogAsync(
                    settings.TmdbApiKey,
                    categoryId,
                    mediaType,
                    settings.MetadataLanguage,
                    settings.Region,
                    page,
                    genreId,
                    year,
                    token).ConfigureAwait(false);
                if (tmdbPage is not null && tmdbPage.Items.Count > 0)
                {
                    return tmdbPage;
                }
            }

            if (!string.IsNullOrWhiteSpace(settings.TraktClientId))
            {
                var traktPage = await _trakt.GetListAsync(
                    settings.TraktClientId,
                    categoryId,
                    mediaType,
                    page,
                    ct: token).ConfigureAwait(false);
                if (traktPage is not null && traktPage.Items.Count > 0)
                {
                    return traktPage;
                }
            }

            return new CatalogPage
            {
                CategoryId = categoryId,
                Page = page,
                TotalPages = 1,
                TotalResults = 0,
                Source = "missing-api-key",
                StatusMessage = $"Category '{categoryId}' requires a TMDb API key or Trakt Client ID. Configure credentials in FanFilm Settings, or use keyless catalogs (Public Domain Movies / TV Airing Today)."
            };
        }, ct).ConfigureAwait(false);
    }

    public async Task<MediaItem?> GetDetailsAsync(string externalId, MediaType mediaType, CancellationToken ct = default)
    {
        var settings = _settingsAccessor();
        var ttl = TimeSpan.FromMinutes(Math.Max(0, settings.MetadataCacheMinutes));
        var cacheKey = $"meta:details:{mediaType}:{externalId}:{settings.MetadataLanguage}";

        return await _cache.GetOrCreateAsync(cacheKey, ttl, async token =>
        {
            if (externalId.StartsWith("tvmaze:", StringComparison.OrdinalIgnoreCase))
            {
                var tvMazeId = externalId.Split(':').Last();
                return await _tvMaze.GetShowDetailsAsync(tvMazeId, token).ConfigureAwait(false);
            }

            if (!string.IsNullOrWhiteSpace(settings.TmdbApiKey))
            {
                var tmdbId = externalId.StartsWith("tmdb:", StringComparison.OrdinalIgnoreCase)
                    ? externalId.Split(':').Last()
                    : externalId;
                return await _tmdb.GetDetailsAsync(settings.TmdbApiKey, tmdbId, mediaType, settings.MetadataLanguage, token)
                    .ConfigureAwait(false);
            }

            return null;
        }, ct).ConfigureAwait(false);
    }

    public Task<List<SeasonInfo>> GetSeasonsAsync(string id, CancellationToken ct = default)
    {
        var settings = _settingsAccessor();
        return _cache.GetOrCreateAsync(
            $"meta:seasons:{id}:{settings.MetadataLanguage}",
            TimeSpan.FromMinutes(Math.Max(0, settings.MetadataCacheMinutes)),
            async token =>
            {
                if (id.StartsWith("tvmaze:", StringComparison.OrdinalIgnoreCase))
                {
                    var tvMazeId = id.Split(':').Last();
                    return await _tvMaze.GetSeasonsAsync(tvMazeId, token).ConfigureAwait(false);
                }

                var tmdbId = id.StartsWith("tmdb:", StringComparison.OrdinalIgnoreCase) ? id.Split(':').Last() : id;
                return await _tmdb.GetSeasonsAsync(settings.TmdbApiKey, tmdbId, settings.MetadataLanguage, token).ConfigureAwait(false);
            },
            ct);
    }

    public Task<List<EpisodeInfo>> GetEpisodesAsync(string id, int seasonNumber, CancellationToken ct = default)
    {
        var settings = _settingsAccessor();
        return _cache.GetOrCreateAsync(
            $"meta:episodes:{id}:{seasonNumber}:{settings.MetadataLanguage}",
            TimeSpan.FromMinutes(Math.Max(0, settings.MetadataCacheMinutes)),
            async token =>
            {
                if (id.StartsWith("tvmaze:", StringComparison.OrdinalIgnoreCase))
                {
                    var tvMazeId = id.Split(':').Last();
                    var eps = await _tvMaze.GetEpisodesAsync(tvMazeId, token).ConfigureAwait(false);
                    return eps.Where(e => e.SeasonNumber == seasonNumber).ToList();
                }

                var tmdbId = id.StartsWith("tmdb:", StringComparison.OrdinalIgnoreCase) ? id.Split(':').Last() : id;
                return await _tmdb.GetEpisodesAsync(settings.TmdbApiKey, tmdbId, seasonNumber, settings.MetadataLanguage, token)
                    .ConfigureAwait(false);
            },
            ct);
    }
}
