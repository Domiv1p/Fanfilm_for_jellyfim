using System.Text.Json;
using FanFilm.Core.Services;

namespace FanFilm.Metadata;

public sealed record XemEpisodeMapping(int SourceSeason, int SourceEpisode, int TargetSeason, int TargetEpisode);

/// <summary>
/// Migrated from script.module.ptw/lib/ptw/libraries/thexem.py.
/// Keyless public API mapping scene/tvdb episode numbering.
/// </summary>
public sealed class TheXemClient
{
    private const string BaseUrl = "https://thexem.info/map/all";
    private readonly HttpClient _http;

    public TheXemClient(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    public async Task<List<XemEpisodeMapping>> GetMappingsAsync(string tvdbId, string origin = "tvdb", string destination = "scene", CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(tvdbId))
        {
            return [];
        }

        var url = $"{BaseUrl}?id={Uri.EscapeDataString(tvdbId)}&origin={Uri.EscapeDataString(origin)}&destination={Uri.EscapeDataString(destination)}";
        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        var mappings = new List<XemEpisodeMapping>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
        {
            return mappings;
        }

        foreach (var entry in data.EnumerateArray())
        {
            if (entry.TryGetProperty(origin, out var src) && entry.TryGetProperty(destination, out var dst) &&
                src.ValueKind == JsonValueKind.Object && dst.ValueKind == JsonValueKind.Object)
            {
                var ss = src.TryGetProperty("season", out var ssEl) && ssEl.ValueKind == JsonValueKind.Number ? ssEl.GetInt32() : 0;
                var se = src.TryGetProperty("episode", out var seEl) && seEl.ValueKind == JsonValueKind.Number ? seEl.GetInt32() : 0;
                var ds = dst.TryGetProperty("season", out var dsEl) && dsEl.ValueKind == JsonValueKind.Number ? dsEl.GetInt32() : 0;
                var de = dst.TryGetProperty("episode", out var deEl) && deEl.ValueKind == JsonValueKind.Number ? deEl.GetInt32() : 0;
                mappings.Add(new XemEpisodeMapping(ss, se, ds, de));
            }
        }

        return mappings;
    }
}
