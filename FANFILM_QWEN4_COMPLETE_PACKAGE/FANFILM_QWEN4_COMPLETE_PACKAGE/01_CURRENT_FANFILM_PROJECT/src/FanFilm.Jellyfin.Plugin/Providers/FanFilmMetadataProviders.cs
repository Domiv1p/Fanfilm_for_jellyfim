using FanFilm.Core.Models;
using FanFilm.Metadata;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Entities;
using MediaBrowser.Model.Providers;

namespace FanFilm.Jellyfin.Plugin.Providers;

public sealed class FanFilmMovieMetadataProvider : IRemoteMetadataProvider<Movie, MovieInfo>
{
    private readonly MetadataService _metadata;
    private readonly HttpClient _http;

    public FanFilmMovieMetadataProvider(MetadataService metadata, HttpClient http)
    {
        _metadata = metadata;
        _http = http;
    }

    public string Name => "FanFilm";

    public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken) =>
        _http.GetAsync(url, cancellationToken);

    public async Task<IEnumerable<RemoteSearchResult>> GetSearchResults(MovieInfo searchInfo, CancellationToken cancellationToken)
    {
        var page = await _metadata.SearchAsync(new SearchQuery
        {
            Query = searchInfo.Name ?? string.Empty,
            MediaType = MediaType.Movie,
            Year = searchInfo.Year,
            RecordHistory = false
        }, cancellationToken).ConfigureAwait(false);

        return page.Items.Select(item => new RemoteSearchResult
        {
            Name = item.Title,
            ProductionYear = item.Year,
            Overview = item.Overview,
            ImageUrl = item.PosterUrl,
            ProviderIds = BuildProviderIds(item.ExternalIds),
            SearchProviderName = Name
        });
    }

    public async Task<MetadataResult<Movie>> GetMetadata(MovieInfo info, CancellationToken cancellationToken)
    {
        var result = new MetadataResult<Movie>();
        info.ProviderIds.TryGetValue("Tmdb", out var tmdbId);
        MediaItem? details = null;

        if (!string.IsNullOrWhiteSpace(tmdbId))
        {
            details = await _metadata.GetDetailsAsync(tmdbId, MediaType.Movie, cancellationToken).ConfigureAwait(false);
        }
        else if (!string.IsNullOrWhiteSpace(info.Name))
        {
            var found = await _metadata.SearchAsync(new SearchQuery
            {
                Query = info.Name,
                MediaType = MediaType.Movie,
                Year = info.Year,
                RecordHistory = false
            }, cancellationToken).ConfigureAwait(false);
            var first = found.Items.FirstOrDefault();
            if (first?.ExternalIds.TmdbId is not null)
            {
                details = await _metadata.GetDetailsAsync(first.ExternalIds.TmdbId, MediaType.Movie, cancellationToken).ConfigureAwait(false);
            }
        }

        if (details is null)
        {
            return result;
        }

        var movie = new Movie
        {
            Name = details.Title,
            OriginalTitle = details.OriginalTitle,
            Overview = details.Overview,
            ProductionYear = details.Year,
            CommunityRating = details.Rating.HasValue ? (float)details.Rating.Value : null,
            Genres = details.Genres.ToArray(),
            ProviderIds = BuildProviderIds(details.ExternalIds)
        };

        result.Item = movie;
        result.HasMetadata = true;
        return result;
    }

    private static Dictionary<string, string> BuildProviderIds(ExternalIds ids)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(ids.TmdbId))
        {
            dict["Tmdb"] = ids.TmdbId;
        }

        if (!string.IsNullOrWhiteSpace(ids.ImdbId))
        {
            dict["Imdb"] = ids.ImdbId;
        }

        return dict;
    }
}

public sealed class FanFilmSeriesMetadataProvider : IRemoteMetadataProvider<Series, SeriesInfo>
{
    private readonly MetadataService _metadata;
    private readonly HttpClient _http;

    public FanFilmSeriesMetadataProvider(MetadataService metadata, HttpClient http)
    {
        _metadata = metadata;
        _http = http;
    }

    public string Name => "FanFilm";

    public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken) =>
        _http.GetAsync(url, cancellationToken);

    public async Task<IEnumerable<RemoteSearchResult>> GetSearchResults(SeriesInfo searchInfo, CancellationToken cancellationToken)
    {
        var page = await _metadata.SearchAsync(new SearchQuery
        {
            Query = searchInfo.Name ?? string.Empty,
            MediaType = MediaType.Series,
            Year = searchInfo.Year,
            RecordHistory = false
        }, cancellationToken).ConfigureAwait(false);

        return page.Items.Select(item => new RemoteSearchResult
        {
            Name = item.Title,
            ProductionYear = item.Year,
            Overview = item.Overview,
            ImageUrl = item.PosterUrl,
            ProviderIds = BuildProviderIds(item.ExternalIds),
            SearchProviderName = Name
        });
    }

    public async Task<MetadataResult<Series>> GetMetadata(SeriesInfo info, CancellationToken cancellationToken)
    {
        var result = new MetadataResult<Series>();
        MediaItem? details = null;
        if (info.ProviderIds.TryGetValue("Tmdb", out var tmdbId) && !string.IsNullOrWhiteSpace(tmdbId))
        {
            details = await _metadata.GetDetailsAsync(tmdbId, MediaType.Series, cancellationToken).ConfigureAwait(false);
        }
        else if (!string.IsNullOrWhiteSpace(info.Name))
        {
            var found = await _metadata.SearchAsync(new SearchQuery
            {
                Query = info.Name,
                MediaType = MediaType.Series,
                Year = info.Year,
                RecordHistory = false
            }, cancellationToken).ConfigureAwait(false);
            details = found.Items.FirstOrDefault();
        }

        if (details is null)
        {
            return result;
        }

        result.Item = new Series
        {
            Name = details.Title,
            OriginalTitle = details.OriginalTitle,
            Overview = details.Overview,
            ProductionYear = details.Year,
            CommunityRating = details.Rating.HasValue ? (float)details.Rating.Value : null,
            Genres = details.Genres.ToArray(),
            ProviderIds = BuildProviderIds(details.ExternalIds)
        };
        result.HasMetadata = true;
        return result;
    }

    private static Dictionary<string, string> BuildProviderIds(ExternalIds ids)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(ids.TmdbId))
        {
            dict["Tmdb"] = ids.TmdbId;
        }

        if (!string.IsNullOrWhiteSpace(ids.ImdbId))
        {
            dict["Imdb"] = ids.ImdbId;
        }

        if (!string.IsNullOrWhiteSpace(ids.TvdbId))
        {
            dict["Tvdb"] = ids.TvdbId;
        }

        return dict;
    }
}

public sealed class FanFilmImageProvider : IRemoteImageProvider
{
    private readonly MetadataService _metadata;
    private readonly HttpClient _http;

    public FanFilmImageProvider(MetadataService metadata, HttpClient http)
    {
        _metadata = metadata;
        _http = http;
    }

    public string Name => "FanFilm";

    public bool Supports(BaseItem item) => item is Movie or Series;

    public IEnumerable<ImageType> GetSupportedImages(BaseItem item) =>
        [ImageType.Primary, ImageType.Backdrop];

    public Task<HttpResponseMessage> GetImageResponse(string url, CancellationToken cancellationToken) =>
        _http.GetAsync(url, cancellationToken);

    public async Task<IEnumerable<RemoteImageInfo>> GetImages(BaseItem item, CancellationToken cancellationToken)
    {
        var list = new List<RemoteImageInfo>();
        if (!item.ProviderIds.TryGetValue("Tmdb", out var tmdbId) || string.IsNullOrWhiteSpace(tmdbId))
        {
            return list;
        }

        var mediaType = item is Series ? MediaType.Series : MediaType.Movie;
        var details = await _metadata.GetDetailsAsync(tmdbId, mediaType, cancellationToken).ConfigureAwait(false);
        if (details is null)
        {
            return list;
        }

        if (!string.IsNullOrWhiteSpace(details.PosterUrl))
        {
            list.Add(new RemoteImageInfo { ProviderName = Name, Type = ImageType.Primary, Url = details.PosterUrl });
        }

        if (!string.IsNullOrWhiteSpace(details.BackdropUrl))
        {
            list.Add(new RemoteImageInfo { ProviderName = Name, Type = ImageType.Backdrop, Url = details.BackdropUrl });
        }

        return list;
    }
}
