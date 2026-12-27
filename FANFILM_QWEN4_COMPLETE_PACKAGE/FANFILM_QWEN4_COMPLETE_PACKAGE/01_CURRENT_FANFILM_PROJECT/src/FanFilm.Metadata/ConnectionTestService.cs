using System.Diagnostics;
using System.Net.Http.Json;
using FanFilm.Configuration;

namespace FanFilm.Metadata;

public sealed record ConnectionTestResult(
    string Service,
    bool Configured,
    bool Reachable,
    bool Authenticated,
    int? HttpStatusCode,
    long LatencyMs,
    string RedactedCredential,
    string Message);

/// <summary>
/// Real connectivity and credential verification service for all external metadata APIs.
/// Never leaks secrets in responses or logs.
/// </summary>
public sealed class ConnectionTestService
{
    private readonly HttpClient _http;

    public ConnectionTestService(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    public async Task<IReadOnlyList<ConnectionTestResult>> TestAllAsync(FanFilmSettings settings, CancellationToken ct = default)
    {
        var results = new List<ConnectionTestResult>
        {
            await TestTvMazeAsync(ct).ConfigureAwait(false),
            await TestAniListAsync(ct).ConfigureAwait(false),
            await TestInternetArchiveAsync(ct).ConfigureAwait(false),
            await TestTmdbAsync(settings.TmdbApiKey, ct).ConfigureAwait(false),
            await TestTraktAsync(settings.TraktClientId, ct).ConfigureAwait(false),
            await TestOpenSubtitlesAsync(settings.OpenSubtitlesApiKey, ct).ConfigureAwait(false)
        };
        return results;
    }

    private async Task<ConnectionTestResult> TestTvMazeAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var resp = await _http.GetAsync("https://api.tvmaze.com/shows/1", ct).ConfigureAwait(false);
            sw.Stop();
            return new ConnectionTestResult("TVMaze", true, resp.IsSuccessStatusCode, true, (int)resp.StatusCode, sw.ElapsedMilliseconds, "(keyless)", resp.IsSuccessStatusCode ? "Reachable." : $"HTTP {(int)resp.StatusCode}");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ConnectionTestResult("TVMaze", true, false, false, null, sw.ElapsedMilliseconds, "(keyless)", ex.Message);
        }
    }

    private async Task<ConnectionTestResult> TestAniListAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var resp = await _http.PostAsJsonAsync("https://graphql.anilist.co", new { query = "query { Media(id: 1, type: ANIME) { id } }" }, ct).ConfigureAwait(false);
            sw.Stop();
            return new ConnectionTestResult("AniList", true, resp.IsSuccessStatusCode, true, (int)resp.StatusCode, sw.ElapsedMilliseconds, "(keyless)", resp.IsSuccessStatusCode ? "Reachable." : $"HTTP {(int)resp.StatusCode}");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ConnectionTestResult("AniList", true, false, false, null, sw.ElapsedMilliseconds, "(keyless)", ex.Message);
        }
    }

    private async Task<ConnectionTestResult> TestInternetArchiveAsync(CancellationToken ct)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            using var resp = await _http.GetAsync("https://archive.org/advancedsearch.php?q=mediatype:movies+AND+collection:feature_films&rows=1&output=json", ct).ConfigureAwait(false);
            sw.Stop();
            return new ConnectionTestResult("Internet Archive", true, resp.IsSuccessStatusCode, true, (int)resp.StatusCode, sw.ElapsedMilliseconds, "(keyless)", resp.IsSuccessStatusCode ? "Reachable." : $"HTTP {(int)resp.StatusCode}");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ConnectionTestResult("Internet Archive", true, false, false, null, sw.ElapsedMilliseconds, "(keyless)", ex.Message);
        }
    }

    private async Task<ConnectionTestResult> TestTmdbAsync(string apiKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new ConnectionTestResult("TMDb", false, false, false, null, 0, "(not set)", "TMDb API key is not configured.");
        }

        var sw = Stopwatch.StartNew();
        try
        {
            using var resp = await _http.GetAsync($"https://api.themoviedb.org/3/configuration?api_key={Uri.EscapeDataString(apiKey)}", ct).ConfigureAwait(false);
            sw.Stop();
            return new ConnectionTestResult("TMDb", true, true, resp.IsSuccessStatusCode, (int)resp.StatusCode, sw.ElapsedMilliseconds, FanFilmSettings.RedactSecret(apiKey), resp.IsSuccessStatusCode ? "Authenticated." : $"Auth failed (HTTP {(int)resp.StatusCode}).");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ConnectionTestResult("TMDb", true, false, false, null, sw.ElapsedMilliseconds, FanFilmSettings.RedactSecret(apiKey), ex.Message);
        }
    }

    private async Task<ConnectionTestResult> TestTraktAsync(string clientId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(clientId))
        {
            return new ConnectionTestResult("Trakt", false, false, false, null, 0, "(not set)", "Trakt Client ID is not configured.");
        }

        var sw = Stopwatch.StartNew();
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.trakt.tv/movies/trending?limit=1");
            req.Headers.Add("trakt-api-version", "2");
            req.Headers.Add("trakt-api-key", clientId);
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            sw.Stop();
            return new ConnectionTestResult("Trakt", true, true, resp.IsSuccessStatusCode, (int)resp.StatusCode, sw.ElapsedMilliseconds, FanFilmSettings.RedactSecret(clientId), resp.IsSuccessStatusCode ? "Authenticated." : $"Auth failed (HTTP {(int)resp.StatusCode}).");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ConnectionTestResult("Trakt", true, false, false, null, sw.ElapsedMilliseconds, FanFilmSettings.RedactSecret(clientId), ex.Message);
        }
    }

    private async Task<ConnectionTestResult> TestOpenSubtitlesAsync(string apiKey, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            return new ConnectionTestResult("OpenSubtitles", false, false, false, null, 0, "(not set)", "OpenSubtitles API key is not configured.");
        }

        var sw = Stopwatch.StartNew();
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, "https://api.opensubtitles.com/api/v1/infos/languages");
            req.Headers.Add("Api-Key", apiKey);
            using var resp = await _http.SendAsync(req, ct).ConfigureAwait(false);
            sw.Stop();
            return new ConnectionTestResult("OpenSubtitles", true, true, resp.IsSuccessStatusCode, (int)resp.StatusCode, sw.ElapsedMilliseconds, FanFilmSettings.RedactSecret(apiKey), resp.IsSuccessStatusCode ? "Authenticated." : $"Auth failed (HTTP {(int)resp.StatusCode}).");
        }
        catch (Exception ex)
        {
            sw.Stop();
            return new ConnectionTestResult("OpenSubtitles", true, false, false, null, sw.ElapsedMilliseconds, FanFilmSettings.RedactSecret(apiKey), ex.Message);
        }
    }
}
