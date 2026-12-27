using System.Diagnostics;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;

namespace FanFilm.Providers;

/// <summary>
/// Parallel source aggregator with per-provider timeouts, error isolation,
/// quality/language ranking, and caching.
/// </summary>
public sealed class SourceAggregator
{
    private readonly ProviderRegistry _registry;
    private readonly CacheService _cache;
    private readonly Func<FanFilmSettings> _settingsAccessor;

    public SourceAggregator(ProviderRegistry registry, CacheService cache, Func<FanFilmSettings> settingsAccessor)
    {
        _registry = registry;
        _cache = cache;
        _settingsAccessor = settingsAccessor;
    }

    public async Task<AggregatedSourcesResult> FindSourcesAsync(SourceSearchRequest request, CancellationToken ct = default)
    {
        var settings = _settingsAccessor();
        var sw = Stopwatch.StartNew();
        var aggregated = new AggregatedSourcesResult
        {
            MediaTitle = request.Title,
            MediaType = request.MediaType,
            Year = request.Year,
            Season = request.Season,
            Episode = request.Episode
        };

        var active = _registry.GetActiveProviders()
            .Where(p => p.IsEnabled())
            .Where(p => request.MediaType == MediaType.Movie ? p.Descriptor.SupportsMovies : p.Descriptor.SupportsSeries)
            .ToList();

        var timeout = TimeSpan.FromSeconds(Math.Clamp(settings.ProviderTimeoutSeconds, 1, 120));
        var tasks = active.Select(async provider =>
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(timeout);
            try
            {
                var found = await provider.SearchAsync(request, cts.Token).ConfigureAwait(false);
                return (Provider: provider, Sources: found, Error: (ProviderSearchError?)null);
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                return (Provider: provider, Sources: (IReadOnlyList<SourceResult>)[], Error: new ProviderSearchError
                {
                    ProviderId = provider.Descriptor.Id,
                    ProviderName = provider.Descriptor.Name,
                    Message = $"Timed out after {timeout.TotalSeconds:0}s",
                    TimedOut = true
                });
            }
            catch (Exception ex)
            {
                return (Provider: provider, Sources: (IReadOnlyList<SourceResult>)[], Error: new ProviderSearchError
                {
                    ProviderId = provider.Descriptor.Id,
                    ProviderName = provider.Descriptor.Name,
                    Message = ex.Message,
                    TimedOut = false
                });
            }
        });

        var results = await Task.WhenAll(tasks).ConfigureAwait(false);
        var minQuality = settings.MinimumQuality;
        var preferredLangs = settings.PreferredAudioLanguages;

        foreach (var r in results)
        {
            if (r.Error is not null)
            {
                aggregated.Errors.Add(r.Error);
            }

            foreach (var src in r.Sources)
            {
                if (src.Quality != SourceQuality.Unknown && (int)src.Quality < minQuality)
                {
                    continue;
                }

                src.Score = ScoreSource(src, preferredLangs);
                aggregated.Sources.Add(src);
            }
        }

        aggregated.Sources = settings.SortSourcesByQuality
            ? aggregated.Sources.OrderByDescending(s => s.Score).ThenByDescending(s => (int)s.Quality).ToList()
            : aggregated.Sources.OrderByDescending(s => s.IsDirectPlayable).ToList();

        sw.Stop();
        aggregated.Elapsed = sw.Elapsed;

        // Cache found sources for fast resolve handoff
        foreach (var src in aggregated.Sources)
        {
            _cache.Set($"src:{src.Id}", src, TimeSpan.FromMinutes(Math.Max(5, settings.SourceCacheMinutes)));
        }

        return aggregated;
    }

    public SourceResult? GetCachedSource(string sourceId) =>
        _cache.TryGet<SourceResult>($"src:{sourceId}", out var src) ? src : null;

    private static int ScoreSource(SourceResult src, List<string> preferredLanguages)
    {
        var score = (int)src.Quality;
        if (src.IsDirectPlayable)
        {
            score += 200;
        }

        if (src.StreamType == "local")
        {
            score += 300;
        }

        var langIdx = preferredLanguages.FindIndex(l => string.Equals(l, src.Language, StringComparison.OrdinalIgnoreCase));
        if (langIdx >= 0)
        {
            score += Math.Max(50, 250 - (langIdx * 75));
        }

        return score;
    }
}
