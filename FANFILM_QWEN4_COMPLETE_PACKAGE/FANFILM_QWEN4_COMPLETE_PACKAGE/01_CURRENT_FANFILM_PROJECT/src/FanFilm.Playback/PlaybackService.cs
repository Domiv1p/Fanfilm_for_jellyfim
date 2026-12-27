using FanFilm.Core.Models;
using FanFilm.Providers;

namespace FanFilm.Playback;

/// <summary>
/// Resolves selected authorized sources into Jellyfin-compatible playback descriptors.
/// </summary>
public sealed class PlaybackService
{
    private readonly ProviderRegistry _registry;
    private readonly SourceAggregator _aggregator;

    public PlaybackService(ProviderRegistry registry, SourceAggregator aggregator)
    {
        _registry = registry;
        _aggregator = aggregator;
    }

    public async Task<PlaybackResolution?> ResolveBySourceIdAsync(string sourceId, CancellationToken ct = default)
    {
        var cached = _aggregator.GetCachedSource(sourceId);
        if (cached is null)
        {
            return null;
        }

        return await ResolveAsync(cached, ct).ConfigureAwait(false);
    }

    public async Task<PlaybackResolution?> ResolveAsync(SourceResult source, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        var provider = _registry.GetActiveById(source.ProviderId);
        if (provider is null)
        {
            return null;
        }

        return await provider.ResolveAsync(source, ct).ConfigureAwait(false);
    }
}
