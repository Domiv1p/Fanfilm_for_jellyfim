using System.Text.Json;
using FanFilm.Core.Models;

namespace FanFilm.Core.Services;

/// <summary>
/// Thread-safe JSON-backed search history store replacing Kodi's SQLite search table.
/// </summary>
public sealed class SearchHistoryStore
{
    private readonly string? _filePath;
    private readonly int _maxEntries;
    private readonly Lock _sync = new();
    private List<SearchHistoryEntry> _entries = [];

    public SearchHistoryStore(string? filePath = null, int maxEntries = 50)
    {
        _filePath = filePath;
        _maxEntries = Math.Max(5, maxEntries);
        Load();
    }

    public IReadOnlyList<SearchHistoryEntry> GetAll()
    {
        lock (_sync)
        {
            return _entries
                .OrderByDescending(e => e.SearchedAtUtc)
                .ToList();
        }
    }

    public SearchHistoryEntry Record(string query, MediaType? mediaType = null, int? year = null)
    {
        var normalized = TitleNormalizer.NormalizeForQuery(query);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("Search query cannot be empty.", nameof(query));
        }

        lock (_sync)
        {
            var existing = _entries.FirstOrDefault(e =>
                string.Equals(e.Query, normalized, StringComparison.OrdinalIgnoreCase) &&
                e.MediaType == mediaType &&
                e.Year == year);

            if (existing is not null)
            {
                existing.HitCount++;
                existing.SearchedAtUtc = DateTimeOffset.UtcNow;
                Save();
                return existing;
            }

            var entry = new SearchHistoryEntry
            {
                Query = normalized,
                MediaType = mediaType,
                Year = year,
                SearchedAtUtc = DateTimeOffset.UtcNow,
                HitCount = 1
            };

            _entries.Add(entry);
            if (_entries.Count > _maxEntries)
            {
                _entries = _entries
                    .OrderByDescending(e => e.SearchedAtUtc)
                    .Take(_maxEntries)
                    .ToList();
            }

            Save();
            return entry;
        }
    }

    public bool Remove(string id)
    {
        lock (_sync)
        {
            var removed = _entries.RemoveAll(e => string.Equals(e.Id, id, StringComparison.OrdinalIgnoreCase)) > 0;
            if (removed)
            {
                Save();
            }

            return removed;
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _entries.Clear();
            Save();
        }
    }

    private void Load()
    {
        if (string.IsNullOrWhiteSpace(_filePath) || !File.Exists(_filePath))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var loaded = JsonSerializer.Deserialize<List<SearchHistoryEntry>>(json);
            if (loaded is not null)
            {
                _entries = loaded;
            }
        }
        catch
        {
            _entries = [];
        }
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_filePath))
        {
            return;
        }

        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(_entries, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }
}

/// <summary>
/// Thread-safe JSON-backed favorites/bookmarks store.
/// </summary>
public sealed class FavoritesStore
{
    private readonly string? _filePath;
    private readonly Lock _sync = new();
    private List<FavoriteEntry> _items = [];

    public FavoritesStore(string? filePath = null)
    {
        _filePath = filePath;
        Load();
    }

    public IReadOnlyList<FavoriteEntry> GetAll(MediaType? mediaType = null)
    {
        lock (_sync)
        {
            var q = _items.AsEnumerable();
            if (mediaType.HasValue)
            {
                q = q.Where(x => x.Item.MediaType == mediaType.Value);
            }

            return q.OrderByDescending(x => x.AddedAtUtc).ToList();
        }
    }

    public FavoriteEntry AddOrUpdate(MediaItem item, string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(item);
        var id = string.IsNullOrWhiteSpace(item.Id)
            ? TitleNormalizer.BuildDeduplicationKey(item.Title, item.Year, item.MediaType)
            : item.Id;

        lock (_sync)
        {
            var existing = _items.FirstOrDefault(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase));
            if (existing is not null)
            {
                existing.Item = item;
                existing.Notes = notes ?? existing.Notes;
                existing.AddedAtUtc = DateTimeOffset.UtcNow;
                Save();
                return existing;
            }

            var entry = new FavoriteEntry
            {
                Id = id,
                Item = item,
                Notes = notes,
                AddedAtUtc = DateTimeOffset.UtcNow
            };
            _items.Add(entry);
            Save();
            return entry;
        }
    }

    public bool Remove(string id)
    {
        lock (_sync)
        {
            var removed = _items.RemoveAll(x => string.Equals(x.Id, id, StringComparison.OrdinalIgnoreCase)) > 0;
            if (removed)
            {
                Save();
            }

            return removed;
        }
    }

    public void Clear()
    {
        lock (_sync)
        {
            _items.Clear();
            Save();
        }
    }

    private void Load()
    {
        if (string.IsNullOrWhiteSpace(_filePath) || !File.Exists(_filePath))
        {
            return;
        }

        try
        {
            var json = File.ReadAllText(_filePath);
            var loaded = JsonSerializer.Deserialize<List<FavoriteEntry>>(json);
            if (loaded is not null)
            {
                _items = loaded;
            }
        }
        catch
        {
            _items = [];
        }
    }

    private void Save()
    {
        if (string.IsNullOrWhiteSpace(_filePath))
        {
            return;
        }

        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrWhiteSpace(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var json = JsonSerializer.Serialize(_items, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_filePath, json);
    }
}
