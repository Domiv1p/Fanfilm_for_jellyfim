using FanFilm.Core.Models;
using FanFilm.Core.Services;
using FanFilm.Metadata;

namespace FanFilm.Search;

/// <summary>
/// Unified search engine covering movies (TMDb + optional Internet Archive),
/// TV series (TMDb + keyless TVMaze), deduplication, pagination, and per-user history.
/// Demo items are never mixed into real search results unless explicitly enabled.
/// </summary>
public sealed class SearchService
{
    private readonly MetadataService _metadata;
    private readonly SearchHistoryStore? _defaultHistory;
    private readonly UserStateService? _userState;
    private readonly Func<string, int, Task<CatalogPage>>? _publicDomainSearch;

    public SearchService(
        MetadataService metadata,
        SearchHistoryStore history,
        Func<string, int, Task<CatalogPage>>? publicDomainSearch = null)
    {
        _metadata = metadata;
        _defaultHistory = history;
        _publicDomainSearch = publicDomainSearch;
    }

    public SearchService(
        MetadataService metadata,
        UserStateService userState,
        Func<string, int, Task<CatalogPage>>? publicDomainSearch = null)
    {
        _metadata = metadata;
        _userState = userState;
        _publicDomainSearch = publicDomainSearch;
    }

    public async Task<CatalogPage> SearchAsync(SearchQuery query, string? userId = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var normalizedQuery = TitleNormalizer.NormalizeForQuery(query.Query);
        if (string.IsNullOrWhiteSpace(normalizedQuery))
        {
            return new CatalogPage { CategoryId = "search:empty", Page = 1, TotalPages = 1, TotalResults = 0 };
        }

        if (query.RecordHistory)
        {
            GetHistoryStore(userId).Record(normalizedQuery, query.MediaType, query.Year);
        }

        var page = await _metadata.SearchAsync(new SearchQuery
        {
            Query = normalizedQuery,
            MediaType = query.MediaType,
            Year = query.Year,
            Language = query.Language,
            Page = Math.Max(1, query.Page),
            PageSize = Math.Clamp(query.PageSize, 1, 50),
            RecordHistory = false
        }, ct).ConfigureAwait(false);

        var combined = new List<MediaItem>(page.Items);
        var sourceLabel = page.Source;
        var statusMsg = page.StatusMessage;

        // Real keyless movie search fallback/enrichment via Internet Archive public-domain movies
        if (_publicDomainSearch is not null && query.MediaType is null or MediaType.Movie && combined.Count == 0)
        {
            var iaPage = await _publicDomainSearch(normalizedQuery, query.Page).ConfigureAwait(false);
            if (iaPage.Items.Count > 0)
            {
                if (query.Year.HasValue)
                {
                    combined.AddRange(iaPage.Items.Where(i => !i.Year.HasValue || i.Year == query.Year));
                }
                else
                {
                    combined.AddRange(iaPage.Items);
                }

                sourceLabel = "internet-archive";
                statusMsg = string.IsNullOrWhiteSpace(statusMsg)
                    ? "Results from Internet Archive (Public Domain)."
                    : statusMsg + " Showing matching public-domain movies from Internet Archive.";
            }
        }

        // Deduplicate by normalized title + year + media type
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var deduped = new List<MediaItem>(combined.Count);
        foreach (var item in combined)
        {
            var key = TitleNormalizer.BuildDeduplicationKey(item.Title, item.Year, item.MediaType);
            if (seen.Add(key))
            {
                deduped.Add(item);
            }
        }

        return new CatalogPage
        {
            CategoryId = page.CategoryId,
            Page = page.Page,
            TotalPages = Math.Max(1, page.TotalPages),
            TotalResults = Math.Max(page.TotalResults, deduped.Count),
            Source = sourceLabel,
            StatusMessage = statusMsg,
            ContainsDemoData = deduped.Any(x => x.IsDemo),
            Items = deduped
        };
    }

    public IReadOnlyList<SearchHistoryEntry> GetHistory(string? userId = null) => GetHistoryStore(userId).GetAll();
    public bool RemoveHistoryEntry(string id, string? userId = null) => GetHistoryStore(userId).Remove(id);
    public void ClearHistory(string? userId = null) => GetHistoryStore(userId).Clear();

    private SearchHistoryStore GetHistoryStore(string? userId) =>
        _userState is not null ? _userState.GetHistory(userId) : _defaultHistory!;
}
