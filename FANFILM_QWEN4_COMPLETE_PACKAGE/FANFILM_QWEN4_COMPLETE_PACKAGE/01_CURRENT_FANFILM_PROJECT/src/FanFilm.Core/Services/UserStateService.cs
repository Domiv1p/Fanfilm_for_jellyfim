using System.Collections.Concurrent;

namespace FanFilm.Core.Services;

/// <summary>
/// Provides isolated per-user SearchHistoryStore and FavoritesStore instances
/// keyed by sanitized Jellyfin user ID, preventing cross-user data leakage.
/// </summary>
public sealed class UserStateService
{
    private readonly string _baseDirectory;
    private readonly ConcurrentDictionary<string, SearchHistoryStore> _histories = new(StringComparer.OrdinalIgnoreCase);
    private readonly ConcurrentDictionary<string, FavoritesStore> _favorites = new(StringComparer.OrdinalIgnoreCase);

    public UserStateService(string baseDirectory)
    {
        _baseDirectory = string.IsNullOrWhiteSpace(baseDirectory)
            ? Path.Combine(AppContext.BaseDirectory, "user-state")
            : baseDirectory;
    }

    public SearchHistoryStore GetHistory(string? userId)
    {
        var key = SanitizeUserKey(userId);
        return _histories.GetOrAdd(key, k =>
            new SearchHistoryStore(Path.Combine(_baseDirectory, "users", k, "search-history.json")));
    }

    public FavoritesStore GetFavorites(string? userId)
    {
        var key = SanitizeUserKey(userId);
        return _favorites.GetOrAdd(key, k =>
            new FavoritesStore(Path.Combine(_baseDirectory, "users", k, "favorites.json")));
    }

    public static string SanitizeUserKey(string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return "default";
        }

        // Prevent path traversal by allowing only safe identifier chars
        var safe = new string(userId.Where(c => char.IsLetterOrDigit(c) || c == '-' || c == '_').ToArray());
        return string.IsNullOrWhiteSpace(safe) ? "default" : safe[..Math.Min(safe.Length, 64)];
    }
}
