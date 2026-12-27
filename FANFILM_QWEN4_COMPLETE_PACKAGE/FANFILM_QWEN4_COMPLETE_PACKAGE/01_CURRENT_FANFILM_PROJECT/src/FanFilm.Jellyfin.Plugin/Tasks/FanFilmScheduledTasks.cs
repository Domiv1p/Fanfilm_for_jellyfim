using FanFilm.Core.Services;
using MediaBrowser.Model.Tasks;

namespace FanFilm.Jellyfin.Plugin.Tasks;

/// <summary>
/// Scheduled task replacing FanFilm service.py cacheCleanTimer().
/// </summary>
public sealed class CacheCleanupTask : IScheduledTask
{
    private readonly CacheService _cache;

    public CacheCleanupTask(CacheService cache)
    {
        _cache = cache;
    }

    public string Name => "FanFilm: Purge Expired Cache";
    public string Key => "FanFilmCacheCleanup";
    public string Description => "Removes expired metadata, search, catalog, and source entries from the FanFilm cache.";
    public string Category => "FanFilm";

    public Task ExecuteAsync(IProgress<double> progress, CancellationToken cancellationToken)
    {
        progress.Report(0);
        _cache.PurgeExpired();
        progress.Report(100);
        return Task.CompletedTask;
    }

    public IEnumerable<TaskTriggerInfo> GetDefaultTriggers() =>
    [
        new TaskTriggerInfo
        {
            Type = TaskTriggerInfoType.IntervalTrigger,
            IntervalTicks = TimeSpan.FromHours(6).Ticks
        }
    ];
}
