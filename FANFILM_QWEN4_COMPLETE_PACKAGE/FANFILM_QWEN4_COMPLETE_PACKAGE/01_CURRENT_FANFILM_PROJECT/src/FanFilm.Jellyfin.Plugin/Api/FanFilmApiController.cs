using System.Security.Claims;
using FanFilm.Catalog;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using FanFilm.Metadata;
using FanFilm.Playback;
using FanFilm.Providers;
using FanFilm.Search;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FanFilm.Jellyfin.Plugin.Api;

[ApiController]
[Route("FanFilm")]
[Authorize]
public sealed class FanFilmApiController : ControllerBase
{
    private readonly SearchService _search;
    private readonly CatalogService _catalog;
    private readonly ProviderRegistry _providers;
    private readonly SourceAggregator _aggregator;
    private readonly PlaybackService _playback;
    private readonly LibraryExportService _exporter;
    private readonly UserStateService _userState;
    private readonly CacheService _cache;
    private readonly AniListClient _aniList;
    private readonly OfficialOEmbedResolver _oEmbed;
    private readonly ConnectionTestService _connectionTests;
    private readonly Func<FanFilmSettings> _settingsAccessor;

    public FanFilmApiController(
        SearchService search,
        CatalogService catalog,
        ProviderRegistry providers,
        SourceAggregator aggregator,
        PlaybackService playback,
        LibraryExportService exporter,
        UserStateService userState,
        CacheService cache,
        AniListClient aniList,
        OfficialOEmbedResolver oEmbed,
        ConnectionTestService connectionTests,
        Func<FanFilmSettings> settingsAccessor)
    {
        _search = search;
        _catalog = catalog;
        _providers = providers;
        _aggregator = aggregator;
        _playback = playback;
        _exporter = exporter;
        _userState = userState;
        _cache = cache;
        _aniList = aniList;
        _oEmbed = oEmbed;
        _connectionTests = connectionTests;
        _settingsAccessor = settingsAccessor;
    }

    [HttpGet("Status")]
    [AllowAnonymous]
    public ActionResult GetStatus()
    {
        var settings = _settingsAccessor();
        var coverage = CanonicalInventoryLoader.GetCoverage();
        return Ok(new
        {
            Plugin = "FanFilm for Jellyfin",
            Version = "5.1.0",
            ActiveProviders = _providers.GetActiveProviders().Count(p => p.IsEnabled()),
            RegisteredProviders = _providers.GetActiveProviders().Count,
            CanonicalInventoryCount = coverage.TotalUniqueEntries,
            CanonicalStatusCounts = coverage.StatusCounts,
            Cache = _cache.GetStats(),
            Configuration = settings.ToRedactedSummary()
        });
    }

    [HttpPost("Connections/Test")]
    public async Task<ActionResult<IReadOnlyList<ConnectionTestResult>>> TestConnections(CancellationToken ct = default) =>
        Ok(await _connectionTests.TestAllAsync(_settingsAccessor(), ct).ConfigureAwait(false));

    [HttpGet("Url/Classify")]
    public ActionResult<ClassifiedMediaUrl> ClassifyUrl([FromQuery] string url) =>
        Ok(MediaHostClassifier.Classify(url));

    [HttpGet("OEmbed")]
    public async Task<ActionResult<OEmbedMetadata>> ResolveOEmbed([FromQuery] string url, CancellationToken ct = default)
    {
        var meta = await _oEmbed.ResolveAsync(url, ct).ConfigureAwait(false);
        return meta is null ? NotFound("Unsupported or unavailable official oEmbed URL (supported: Vimeo, Dailymotion, YouTube).") : Ok(meta);
    }

    [HttpGet("Inventory")]
    public ActionResult GetCanonicalInventory([FromQuery] string? status = null, [FromQuery] string? category = null)
    {
        var items = CanonicalInventoryLoader.GetAll().AsEnumerable();
        if (!string.IsNullOrWhiteSpace(status))
        {
            items = items.Where(e => string.Equals(e.MigrationStatus, status, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(category))
        {
            items = items.Where(e => string.Equals(e.Category, category, StringComparison.OrdinalIgnoreCase));
        }

        return Ok(items.ToList());
    }

    [HttpGet("Coverage")]
    [AllowAnonymous]
    public ActionResult GetCanonicalCoverage() => Ok(CanonicalInventoryLoader.GetCoverage());

    [HttpGet("Anime")]
    public async Task<ActionResult<CatalogPage>> SearchAnime([FromQuery] string query, [FromQuery] int page = 1, CancellationToken ct = default) =>
        Ok(await _aniList.SearchAnimeAsync(query ?? string.Empty, page, ct: ct).ConfigureAwait(false));

    [HttpGet("Anime/Trending")]
    public async Task<ActionResult<CatalogPage>> TrendingAnime([FromQuery] int page = 1, CancellationToken ct = default) =>
        Ok(await _aniList.GetTrendingAnimeAsync(page, ct: ct).ConfigureAwait(false));

    [HttpGet("Diagnostics")]
    public async Task<ActionResult> GetDiagnostics(CancellationToken ct = default)
    {
        var settings = _settingsAccessor();
        var health = await CheckAllProviderHealthAsync(ct).ConfigureAwait(false);
        return Ok(new
        {
            Version = "5.1.0",
            TimestampUtc = DateTimeOffset.UtcNow,
            ValidationErrors = settings.Validate(),
            Cache = _cache.GetStats(),
            Configuration = settings.ToRedactedSummary(),
            ProviderHealth = health
        });
    }

    [HttpGet("Categories")]
    public ActionResult GetCategories([FromQuery] MediaType? mediaType = null) =>
        Ok(_catalog.GetCategories(mediaType));

    [HttpGet("Catalog/{categoryId}")]
    public async Task<ActionResult<CatalogPage>> GetCatalog(
        [FromRoute] string categoryId,
        [FromQuery] MediaType mediaType = MediaType.Movie,
        [FromQuery] int page = 1,
        [FromQuery] int? genreId = null,
        [FromQuery] int? year = null,
        CancellationToken ct = default) =>
        Ok(await _catalog.GetCatalogAsync(categoryId, mediaType, page, genreId, year, ct).ConfigureAwait(false));

    [HttpGet("Search")]
    public async Task<ActionResult<CatalogPage>> Search(
        [FromQuery] string query,
        [FromQuery] MediaType? mediaType = null,
        [FromQuery] int? year = null,
        [FromQuery] int page = 1,
        [FromQuery] bool recordHistory = true,
        CancellationToken ct = default)
    {
        var result = await _search.SearchAsync(new SearchQuery
        {
            Query = query ?? string.Empty,
            MediaType = mediaType,
            Year = year,
            Page = page,
            RecordHistory = recordHistory
        }, ResolveUserId(), ct).ConfigureAwait(false);
        return Ok(result);
    }

    [HttpGet("Search/History")]
    public ActionResult GetSearchHistory() => Ok(_search.GetHistory(ResolveUserId()));

    [HttpDelete("Search/History/{id}")]
    public ActionResult DeleteSearchHistory([FromRoute] string id) =>
        _search.RemoveHistoryEntry(id, ResolveUserId()) ? NoContent() : NotFound();

    [HttpDelete("Search/History")]
    public ActionResult ClearSearchHistory()
    {
        _search.ClearHistory(ResolveUserId());
        return NoContent();
    }

    [HttpGet("Details/{mediaType}/{id}")]
    public async Task<ActionResult<MediaItem>> GetDetails(
        [FromRoute] MediaType mediaType,
        [FromRoute] string id,
        CancellationToken ct = default)
    {
        var details = await _catalog.GetDetailsAsync(id, mediaType, ct).ConfigureAwait(false);
        return details is null ? NotFound() : Ok(details);
    }

    [HttpGet("Series/{id}/Seasons")]
    public async Task<ActionResult<List<SeasonInfo>>> GetSeasons([FromRoute] string id, CancellationToken ct = default) =>
        Ok(await _catalog.GetSeasonsAsync(id, ct).ConfigureAwait(false));

    [HttpGet("Series/{id}/Seasons/{seasonNumber:int}/Episodes")]
    public async Task<ActionResult<List<EpisodeInfo>>> GetEpisodes(
        [FromRoute] string id,
        [FromRoute] int seasonNumber,
        CancellationToken ct = default) =>
        Ok(await _catalog.GetEpisodesAsync(id, seasonNumber, ct).ConfigureAwait(false));

    [HttpGet("Providers")]
    public ActionResult GetProviders([FromQuery] bool includeLegacy = true) =>
        Ok(_providers.GetAllDescriptors(includeLegacy));

    [HttpGet("Providers/Health")]
    public async Task<ActionResult<List<ProviderHealthReport>>> GetProviderHealth(CancellationToken ct = default) =>
        Ok(await CheckAllProviderHealthAsync(ct).ConfigureAwait(false));

    [HttpGet("Sources")]
    public async Task<ActionResult<AggregatedSourcesResult>> FindSources(
        [FromQuery] string title,
        [FromQuery] MediaType mediaType = MediaType.Movie,
        [FromQuery] int? year = null,
        [FromQuery] int? season = null,
        [FromQuery] int? episode = null,
        [FromQuery] string? originalTitle = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return BadRequest("Query parameter 'title' is required.");
        }

        return Ok(await _aggregator.FindSourcesAsync(new SourceSearchRequest(
            title, mediaType, year, season, episode, originalTitle), ct).ConfigureAwait(false));
    }

    [HttpPost("Playback/Resolve/{sourceId}")]
    public async Task<ActionResult<PlaybackResolution>> ResolvePlayback(
        [FromRoute] string sourceId,
        CancellationToken ct = default)
    {
        var resolved = await _playback.ResolveBySourceIdAsync(sourceId, ct).ConfigureAwait(false);
        return resolved is null ? NotFound("Source not found or expired. Re-run source search.") : Ok(resolved);
    }

    /// <summary>
    /// Safe playback stream endpoint supporting HTTP Range requests (seek/pause/resume)
    /// for local files and SSRF-validated authorized HTTP(S) media sources.
    /// </summary>
    [HttpGet("Stream/{sourceId}")]
    public async Task<IActionResult> StreamSource([FromRoute] string sourceId, CancellationToken ct = default)
    {
        var resolved = await _playback.ResolveBySourceIdAsync(sourceId, ct).ConfigureAwait(false);
        if (resolved is null)
        {
            return NotFound("Source not found or expired.");
        }

        if (resolved.StreamType == "local")
        {
            if (!System.IO.File.Exists(resolved.ResolvedUrl))
            {
                return NotFound("Local media file not found.");
            }

            return PhysicalFile(resolved.ResolvedUrl, resolved.MimeType ?? "video/mp4", enableRangeProcessing: true);
        }

        var settings = _settingsAccessor();
        if (!UrlSecurityValidator.IsPublicHttpUrl(resolved.ResolvedUrl, settings.AllowlistedFeedHosts, resolveDns: true, out var targetUri, out var reason))
        {
            return BadRequest($"Blocked unsafe stream URL: {reason}");
        }

        return Redirect(targetUri!.ToString());
    }

    [HttpPost("Library/ExportMovie")]
    public async Task<ActionResult<LibraryExportResult>> ExportMovie(
        [FromBody] ExportMovieRequest request,
        CancellationToken ct = default)
    {
        if (request?.Item is null || string.IsNullOrWhiteSpace(request.SourceId))
        {
            return BadRequest("Both 'item' and 'sourceId' are required.");
        }

        var resolved = await _playback.ResolveBySourceIdAsync(request.SourceId, ct).ConfigureAwait(false);
        if (resolved is null)
        {
            return NotFound("Source not found or expired. Re-run source search.");
        }

        var export = _exporter.ExportMovie(request.Item, resolved);
        return export.Success ? Ok(export) : BadRequest(export);
    }

    [HttpPost("Library/ExportEpisode")]
    public async Task<ActionResult<LibraryExportResult>> ExportEpisode(
        [FromBody] ExportEpisodeRequest request,
        CancellationToken ct = default)
    {
        if (request?.Series is null || string.IsNullOrWhiteSpace(request.SourceId))
        {
            return BadRequest("Both 'series' and 'sourceId' are required.");
        }

        var resolved = await _playback.ResolveBySourceIdAsync(request.SourceId, ct).ConfigureAwait(false);
        if (resolved is null)
        {
            return NotFound("Source not found or expired. Re-run source search.");
        }

        var export = _exporter.ExportEpisode(
            request.Series,
            request.SeasonNumber,
            request.EpisodeNumber,
            request.EpisodeTitle ?? $"Episode {request.EpisodeNumber}",
            resolved,
            request.EpisodeOverview);
        return export.Success ? Ok(export) : BadRequest(export);
    }

    [HttpGet("Favorites")]
    public ActionResult GetFavorites([FromQuery] MediaType? mediaType = null) =>
        Ok(_userState.GetFavorites(ResolveUserId()).GetAll(mediaType));

    [HttpPost("Favorites")]
    public ActionResult AddFavorite([FromBody] MediaItem item) =>
        Ok(_userState.GetFavorites(ResolveUserId()).AddOrUpdate(item));

    [HttpDelete("Favorites/{id}")]
    public ActionResult RemoveFavorite([FromRoute] string id) =>
        _userState.GetFavorites(ResolveUserId()).Remove(id) ? NoContent() : NotFound();

    [HttpPost("Cache/Clear")]
    public ActionResult ClearCache([FromQuery] string? prefix = null)
    {
        var removed = string.IsNullOrWhiteSpace(prefix)
            ? _cache.ClearAll()
            : _cache.InvalidateByPrefix(prefix);
        return Ok(new { Removed = removed, Prefix = prefix ?? "*" });
    }

    private async Task<List<ProviderHealthReport>> CheckAllProviderHealthAsync(CancellationToken ct)
    {
        var reports = new List<ProviderHealthReport>();
        foreach (var provider in _providers.GetActiveProviders())
        {
            if (provider is IProviderHealthCheck hc)
            {
                reports.Add(await hc.CheckHealthAsync(ct).ConfigureAwait(false));
            }
            else
            {
                reports.Add(new ProviderHealthReport(
                    provider.Descriptor.Id,
                    provider.Descriptor.Name,
                    provider.IsEnabled(),
                    provider.IsEnabled(),
                    provider.IsEnabled() ? "enabled" : "disabled",
                    "No health check implemented.",
                    0,
                    DateTimeOffset.UtcNow));
            }
        }

        return reports;
    }

    private string ResolveUserId()
    {
        var claim = User?.FindFirst("Jellyfin-UserId")?.Value
            ?? User?.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User?.Identity?.Name;
        return UserStateService.SanitizeUserKey(claim);
    }
}

public sealed class ExportMovieRequest
{
    public MediaItem? Item { get; set; }
    public string SourceId { get; set; } = string.Empty;
}

public sealed class ExportEpisodeRequest
{
    public MediaItem? Series { get; set; }
    public int SeasonNumber { get; set; }
    public int EpisodeNumber { get; set; }
    public string? EpisodeTitle { get; set; }
    public string? EpisodeOverview { get; set; }
    public string SourceId { get; set; } = string.Empty;
}
