using FanFilm.Core.Models;
using FanFilm.Metadata;

namespace FanFilm.Catalog;

/// <summary>
/// Movie and TV discovery catalogs mirroring FanFilm navigator/indexers.
/// Demo items are strictly separated from real catalogs.
/// </summary>
public sealed class CatalogService
{
    private readonly MetadataService _metadata;
    private readonly Func<string?, int, Task<CatalogPage>>? _publicDomainLoader;
    private readonly Func<IReadOnlyList<MediaItem>>? _demoAccessor;
    private readonly Func<bool>? _demoEnabled;

    public static IReadOnlyList<CatalogCategory> DefaultCategories { get; } =
    [
        new() { Id = "public_domain", Name = "Public Domain Movies", Description = "Real keyless feature films from Internet Archive (MP4)", MediaType = MediaType.Movie, FilterGroup = "movies", RequiresApiKey = false },
        new() { Id = "trending", Name = "Trending Movies", Description = "Currently trending movies (requires TMDb/Trakt key)", MediaType = MediaType.Movie, FilterGroup = "movies", RequiresApiKey = true },
        new() { Id = "popular", Name = "Popular Movies", Description = "Most popular movies (requires TMDb/Trakt key)", MediaType = MediaType.Movie, FilterGroup = "movies", RequiresApiKey = true },
        new() { Id = "top_rated", Name = "Top Rated Movies", Description = "Highest rated movies (requires TMDb key)", MediaType = MediaType.Movie, FilterGroup = "movies", RequiresApiKey = true },
        new() { Id = "now_playing", Name = "Now Playing", Description = "Recently released movies (requires TMDb key)", MediaType = MediaType.Movie, FilterGroup = "movies", RequiresApiKey = true },
        new() { Id = "upcoming", Name = "Upcoming Movies", Description = "Soon to be released (requires TMDb key)", MediaType = MediaType.Movie, FilterGroup = "movies", RequiresApiKey = true },
        new() { Id = "airing_today", Name = "Airing Today", Description = "Keyless TV schedule via TVMaze (or TMDb if configured)", MediaType = MediaType.Series, FilterGroup = "tv", RequiresApiKey = false },
        new() { Id = "trending", Name = "Trending Series", Description = "Currently trending TV series (requires TMDb/Trakt key)", MediaType = MediaType.Series, FilterGroup = "tv", RequiresApiKey = true },
        new() { Id = "popular", Name = "Popular Series", Description = "Most popular TV series (requires TMDb/Trakt key)", MediaType = MediaType.Series, FilterGroup = "tv", RequiresApiKey = true },
        new() { Id = "top_rated", Name = "Top Rated Series", Description = "Highest rated TV series (requires TMDb key)", MediaType = MediaType.Series, FilterGroup = "tv", RequiresApiKey = true },
        new() { Id = "now_playing", Name = "On The Air", Description = "Currently airing TV series (requires TMDb key)", MediaType = MediaType.Series, FilterGroup = "tv", RequiresApiKey = true }
    ];

    public CatalogService(
        MetadataService metadata,
        Func<IReadOnlyList<MediaItem>>? demoAccessor = null,
        Func<string?, int, Task<CatalogPage>>? publicDomainLoader = null,
        Func<bool>? demoEnabled = null)
    {
        _metadata = metadata;
        _demoAccessor = demoAccessor;
        _publicDomainLoader = publicDomainLoader;
        _demoEnabled = demoEnabled;
    }

    public IReadOnlyList<CatalogCategory> GetCategories(MediaType? mediaType = null) =>
        mediaType.HasValue
            ? DefaultCategories.Where(c => c.MediaType == mediaType.Value).ToList()
            : DefaultCategories;

    public async Task<CatalogPage> GetCatalogAsync(
        string categoryId,
        MediaType mediaType,
        int page = 1,
        int? genreId = null,
        int? year = null,
        CancellationToken ct = default)
    {
        if (string.Equals(categoryId, "public_domain", StringComparison.OrdinalIgnoreCase))
        {
            if (_publicDomainLoader is null)
            {
                return new CatalogPage
                {
                    CategoryId = "public_domain",
                    Source = "internet-archive",
                    StatusMessage = "Internet Archive provider is not configured."
                };
            }

            return await _publicDomainLoader(null, page).ConfigureAwait(false);
        }

        if (string.Equals(categoryId, "open_media", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(categoryId, "demo", StringComparison.OrdinalIgnoreCase))
        {
            if (_demoEnabled is not null && !_demoEnabled())
            {
                return new CatalogPage
                {
                    CategoryId = "demo",
                    Page = 1,
                    TotalPages = 1,
                    TotalResults = 0,
                    Source = "demo-disabled",
                    ContainsDemoData = false,
                    StatusMessage = "Demo catalog is disabled in production settings. Enable 'EnableDemoCatalog' only for testing."
                };
            }

            var items = _demoAccessor?.Invoke().ToList() ?? [];
            return new CatalogPage
            {
                CategoryId = "demo",
                Page = 1,
                TotalPages = 1,
                TotalResults = items.Count,
                Source = "demo-open-media",
                ContainsDemoData = true,
                StatusMessage = "[DEMO] Creative Commons sample films for playback testing.",
                Items = items
            };
        }

        return await _metadata.GetCatalogAsync(categoryId, mediaType, page, genreId, year, ct).ConfigureAwait(false);
    }

    public Task<MediaItem?> GetDetailsAsync(string id, MediaType mediaType, CancellationToken ct = default)
    {
        if (id.StartsWith("openmedia:", StringComparison.OrdinalIgnoreCase) && _demoAccessor is not null)
        {
            return Task.FromResult(_demoAccessor().FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase)));
        }

        return _metadata.GetDetailsAsync(id, mediaType, ct);
    }

    public Task<List<SeasonInfo>> GetSeasonsAsync(string id, CancellationToken ct = default) =>
        _metadata.GetSeasonsAsync(id, ct);

    public Task<List<EpisodeInfo>> GetEpisodesAsync(string id, int seasonNumber, CancellationToken ct = default) =>
        _metadata.GetEpisodesAsync(id, seasonNumber, ct);
}
