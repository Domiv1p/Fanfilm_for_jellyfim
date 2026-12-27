using System.Collections.Concurrent;

namespace FanFilm.Core.Services;

public sealed record CacheStats(int EntryCount, long Hits, long Misses, long Evictions);

/// <summary>
/// Thread-safe in-memory TTL cache with per-key in-flight request deduplication (singleflight)
/// and selective prefix invalidation.
/// </summary>
public sealed class CacheService
{
    private sealed record CacheEntry(object? Value, DateTimeOffset ExpiresAtUtc);

    private readonly ConcurrentDictionary<string, CacheEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new(StringComparer.OrdinalIgnoreCase);

    private long _hits;
    private long _misses;
    private long _evictions;

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        TimeSpan ttl,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(factory);

        if (TryGet<T>(key, out var cached))
        {
            return cached!;
        }

        var keyLock = _locks.GetOrAdd(key, static _ => new SemaphoreSlim(1, 1));
        await keyLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (TryGet<T>(key, out cached))
            {
                return cached!;
            }

            var value = await factory(cancellationToken).ConfigureAwait(false);
            if (ttl > TimeSpan.Zero)
            {
                _entries[key] = new CacheEntry(value, DateTimeOffset.UtcNow.Add(ttl));
            }

            return value;
        }
        finally
        {
            keyLock.Release();
        }
    }

    public bool TryGet<T>(string key, out T? value)
    {
        if (_entries.TryGetValue(key, out var entry))
        {
            if (entry.ExpiresAtUtc > DateTimeOffset.UtcNow)
            {
                Interlocked.Increment(ref _hits);
                value = entry.Value is T typed ? typed : default;
                return true;
            }

            if (_entries.TryRemove(key, out _))
            {
                Interlocked.Increment(ref _evictions);
            }
        }

        Interlocked.Increment(ref _misses);
        value = default;
        return false;
    }

    public void Set<T>(string key, T value, TimeSpan ttl)
    {
        if (ttl <= TimeSpan.Zero)
        {
            _entries.TryRemove(key, out _);
            return;
        }

        _entries[key] = new CacheEntry(value, DateTimeOffset.UtcNow.Add(ttl));
    }

    public int InvalidateByPrefix(string prefix)
    {
        var removed = 0;
        foreach (var key in _entries.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) && _entries.TryRemove(key, out _))
            {
                removed++;
            }
        }

        return removed;
    }

    public int ClearAll()
    {
        var count = _entries.Count;
        _entries.Clear();
        return count;
    }

    public int PurgeExpired()
    {
        var now = DateTimeOffset.UtcNow;
        var removed = 0;
        foreach (var kvp in _entries)
        {
            if (kvp.Value.ExpiresAtUtc <= now && _entries.TryRemove(kvp.Key, out _))
            {
                Interlocked.Increment(ref _evictions);
                removed++;
            }
        }

        return removed;
    }

    public CacheStats GetStats() => new(
        _entries.Count,
        Interlocked.Read(ref _hits),
        Interlocked.Read(ref _misses),
        Interlocked.Read(ref _evictions));
}
