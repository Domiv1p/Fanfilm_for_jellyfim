namespace FanFilm.Core.Models;

public enum MediaType
{
    Movie,
    Series,
    Season,
    Episode,
    Channel
}

public sealed class ExternalIds
{
    public string? TmdbId { get; set; }
    public string? ImdbId { get; set; }
    public string? TvdbId { get; set; }
    public string? TraktId { get; set; }
    public string? TvMazeId { get; set; }
}

public sealed class PersonCredit
{
    public string Name { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string Department { get; set; } = "Cast";
    public string? ImageUrl { get; set; }
}

public sealed class MediaItem
{
    public string Id { get; set; } = string.Empty;
    public MediaType MediaType { get; set; } = MediaType.Movie;
    public string Title { get; set; } = string.Empty;
    public string? OriginalTitle { get; set; }
    public List<string> AlternateTitles { get; set; } = [];
    public string? Overview { get; set; }
    public int? Year { get; set; }
    public DateOnly? ReleaseDate { get; set; }
    public double? Rating { get; set; }
    public int? VoteCount { get; set; }
    public int? RuntimeMinutes { get; set; }
    public string? Certification { get; set; }
    public string? OriginalLanguage { get; set; }
    public string? Network { get; set; }
    public string? Status { get; set; }
    public string? PosterUrl { get; set; }
    public string? BackdropUrl { get; set; }
    public string? TrailerUrl { get; set; }
    public List<string> Genres { get; set; } = [];
    public List<PersonCredit> Credits { get; set; } = [];
    public ExternalIds ExternalIds { get; set; } = new();
    public int? SeasonNumber { get; set; }
    public int? EpisodeNumber { get; set; }
    public bool IsDemo { get; set; }
    public string SourceCatalog { get; set; } = "fanfilm";
}

public sealed class SeasonInfo
{
    public int SeasonNumber { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Overview { get; set; }
    public int EpisodeCount { get; set; }
    public DateOnly? AirDate { get; set; }
    public string? PosterUrl { get; set; }
}

public sealed class EpisodeInfo
{
    public int SeasonNumber { get; set; }
    public int EpisodeNumber { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Overview { get; set; }
    public DateOnly? AirDate { get; set; }
    public int? RuntimeMinutes { get; set; }
    public double? Rating { get; set; }
    public string? StillUrl { get; set; }
    public ExternalIds ExternalIds { get; set; } = new();
}

public sealed class CatalogCategory
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public MediaType MediaType { get; set; } = MediaType.Movie;
    public string? FilterGroup { get; set; }
    public bool RequiresApiKey { get; set; }
}

public sealed class CatalogPage
{
    public string CategoryId { get; set; } = string.Empty;
    public int Page { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalResults { get; set; }
    public string Source { get; set; } = string.Empty;
    public string? StatusMessage { get; set; }
    public bool ContainsDemoData { get; set; }
    public List<MediaItem> Items { get; set; } = [];
}

public sealed class SearchQuery
{
    public string Query { get; set; } = string.Empty;
    public MediaType? MediaType { get; set; }
    public int? Year { get; set; }
    public string? Language { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public bool RecordHistory { get; set; } = true;
}

public sealed class SearchHistoryEntry
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string Query { get; set; } = string.Empty;
    public MediaType? MediaType { get; set; }
    public int? Year { get; set; }
    public DateTimeOffset SearchedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public int HitCount { get; set; } = 1;
}

public sealed class FavoriteEntry
{
    public string Id { get; set; } = string.Empty;
    public MediaItem Item { get; set; } = new();
    public DateTimeOffset AddedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string? Notes { get; set; }
}
