using System.Text.Json;
using FanFilm.Core.Models;

namespace FanFilm.Metadata;

/// <summary>
/// Migrated from script.module.ptw/lib/ptw/libraries/subtitles.py.
/// Uses the official OpenSubtitles REST API v1 (requires user API key) — no scraping.
/// </summary>
public sealed class SubtitlesService
{
    private const string OpenSubtitlesBase = "https://api.opensubtitles.com/api/v1";
    private readonly HttpClient _http;

    public SubtitlesService(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    public async Task<List<SubtitleTrack>> SearchOpenSubtitlesAsync(
        string apiKey,
        string query,
        string language = "pl",
        string? imdbId = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(apiKey) || (string.IsNullOrWhiteSpace(query) && string.IsNullOrWhiteSpace(imdbId)))
        {
            return [];
        }

        var url = $"{OpenSubtitlesBase}/subtitles?languages={Uri.EscapeDataString(language)}";
        if (!string.IsNullOrWhiteSpace(imdbId))
        {
            url += $"&imdb_id={Uri.EscapeDataString(imdbId.TrimStart('t'))}";
        }
        else
        {
            url += $"&query={Uri.EscapeDataString(query)}";
        }

        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Add("Api-Key", apiKey);
        req.Headers.Add("Accept", "application/json");

        using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
        if (!resp.IsSuccessStatusCode)
        {
            return [];
        }

        var json = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        var tracks = new List<SubtitleTrack>();
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("data", out var data) || data.ValueKind != JsonValueKind.Array)
        {
            return tracks;
        }

        foreach (var entry in data.EnumerateArray())
        {
            if (!entry.TryGetProperty("attributes", out var attr) || attr.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var lang = attr.TryGetProperty("language", out var l) ? l.GetString() ?? language : language;
            var release = attr.TryGetProperty("release", out var r) ? r.GetString() ?? "Subtitle" : "Subtitle";
            var urlValue = attr.TryGetProperty("url", out var u) ? u.GetString() ?? string.Empty : string.Empty;
            tracks.Add(new SubtitleTrack
            {
                Language = lang,
                Label = release,
                Format = "srt",
                Url = urlValue
            });
        }

        return tracks;
    }
}
