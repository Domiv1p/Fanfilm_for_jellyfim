using System.Text.Json;
using System.Text.RegularExpressions;
using FanFilm.Core.Models;
using FanFilm.Core.Services;

namespace FanFilm.Metadata;

/// <summary>
/// Public keyless TVMaze API client (https://api.tvmaze.com).
/// Supports TV search, show details, seasons, episodes (incl. specials), and daily schedule.
/// </summary>
public sealed partial class TvMazeClient
{
    private const string BaseUrl = "https://api.tvmaze.com";
    private readonly HttpClient _http;

    public TvMazeClient(HttpClient http)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
    }

    public async Task<List<MediaItem>> SearchShowsAsync(string query, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return [];
        }

        var url = $"{BaseUrl}/search/shows?q={Uri.EscapeDataString(query)}";
        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        if (json is null)
        {
            return [];
        }

        var items = new List<MediaItem>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return items;
        }

        foreach (var entry in doc.RootElement.EnumerateArray())
        {
            if (entry.TryGetProperty("show", out var show))
            {
                items.Add(ParseShow(show));
            }
        }

        return items;
    }

    public async Task<MediaItem?> GetShowDetailsAsync(string tvMazeId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(tvMazeId))
        {
            return null;
        }

        var url = $"{BaseUrl}/shows/{Uri.EscapeDataString(tvMazeId)}?embed=cast";
        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        if (json is null)
        {
            return null;
        }

        using var doc = JsonDocument.Parse(json);
        var item = ParseShow(doc.RootElement);
        if (doc.RootElement.TryGetProperty("_embedded", out var embedded) &&
            embedded.TryGetProperty("cast", out var castArr) &&
            castArr.ValueKind == JsonValueKind.Array)
        {
            foreach (var c in castArr.EnumerateArray().Take(15))
            {
                var person = c.TryGetProperty("person", out var p) ? p : default;
                var character = c.TryGetProperty("character", out var ch) ? ch : default;
                var name = person.ValueKind == JsonValueKind.Object ? GetString(person, "name") : null;
                if (!string.IsNullOrWhiteSpace(name))
                {
                    item.Credits.Add(new PersonCredit
                    {
                        Name = name,
                        Role = character.ValueKind == JsonValueKind.Object ? GetString(character, "name") ?? string.Empty : string.Empty,
                        Department = "Cast",
                        ImageUrl = person.ValueKind == JsonValueKind.Object && person.TryGetProperty("image", out var pImg) && pImg.ValueKind == JsonValueKind.Object
                            ? GetString(pImg, "medium")
                            : null
                    });
                }
            }
        }

        return item;
    }

    public async Task<List<SeasonInfo>> GetSeasonsAsync(string tvMazeId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(tvMazeId))
        {
            return [];
        }

        var url = $"{BaseUrl}/shows/{Uri.EscapeDataString(tvMazeId)}/seasons";
        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        if (json is null)
        {
            return [];
        }

        var list = new List<SeasonInfo>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        foreach (var s in doc.RootElement.EnumerateArray())
        {
            var num = GetInt(s, "number") ?? 0;
            var name = GetString(s, "name");
            list.Add(new SeasonInfo
            {
                SeasonNumber = num,
                Name = string.IsNullOrWhiteSpace(name) ? (num == 0 ? "Specials" : $"Season {num}") : name,
                Overview = StripHtml(GetString(s, "summary")),
                EpisodeCount = GetInt(s, "episodeOrder") ?? 0,
                AirDate = ParseDate(GetString(s, "premiereDate")),
                PosterUrl = s.TryGetProperty("image", out var img) && img.ValueKind == JsonValueKind.Object
                    ? GetString(img, "original") ?? GetString(img, "medium")
                    : null
            });
        }

        return list;
    }

    public async Task<List<EpisodeInfo>> GetEpisodesAsync(string tvMazeId, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(tvMazeId))
        {
            return [];
        }

        var url = $"{BaseUrl}/shows/{Uri.EscapeDataString(tvMazeId)}/episodes?specials=1";
        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);
        if (json is null)
        {
            return [];
        }

        var list = new List<EpisodeInfo>();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return list;
        }

        foreach (var ep in doc.RootElement.EnumerateArray())
        {
            var number = GetInt(ep, "number");
            var type = GetString(ep, "type");
            var season = string.Equals(type, "insignificant_special", StringComparison.OrdinalIgnoreCase) || !number.HasValue
                ? 0
                : GetInt(ep, "season") ?? 1;

            list.Add(new EpisodeInfo
            {
                SeasonNumber = season,
                EpisodeNumber = number ?? 0,
                Name = GetString(ep, "name") ?? string.Empty,
                Overview = StripHtml(GetString(ep, "summary")),
                AirDate = ParseDate(GetString(ep, "airdate")),
                RuntimeMinutes = GetInt(ep, "runtime"),
                Rating = ep.TryGetProperty("rating", out var r) && r.ValueKind == JsonValueKind.Object ? GetDouble(r, "average") : null,
                StillUrl = ep.TryGetProperty("image", out var img) && img.ValueKind == JsonValueKind.Object ? GetString(img, "original") : null,
                ExternalIds = new ExternalIds { TvMazeId = GetInt(ep, "id")?.ToString() }
            });
        }

        return list;
    }

    public async Task<CatalogPage> GetScheduleAsync(string countryCode = "US", DateOnly? date = null, CancellationToken ct = default)
    {
        var d = (date ?? DateOnly.FromDateTime(DateTime.UtcNow)).ToString("yyyy-MM-dd");
        var url = $"{BaseUrl}/schedule?country={Uri.EscapeDataString(countryCode)}&date={d}";
        var json = await HttpRetryHelper.GetStringWithRetryAsync(_http, url, cancellationToken: ct).ConfigureAwait(false);

        var page = new CatalogPage
        {
            CategoryId = "airing_today",
            Page = 1,
            TotalPages = 1,
            Source = "tvmaze"
        };

        if (json is null)
        {
            return page;
        }

        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array)
        {
            return page;
        }

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in doc.RootElement.EnumerateArray())
        {
            if (!entry.TryGetProperty("show", out var show))
            {
                continue;
            }

            var item = ParseShow(show);
            item.SeasonNumber = GetInt(entry, "season");
            item.EpisodeNumber = GetInt(entry, "number");
            if (seen.Add(item.Id))
            {
                page.Items.Add(item);
            }

            if (page.Items.Count >= 40)
            {
                break;
            }
        }

        page.TotalResults = page.Items.Count;
        return page;
    }

    private static MediaItem ParseShow(JsonElement show)
    {
        var id = GetInt(show, "id")?.ToString() ?? string.Empty;
        var premiered = ParseDate(GetString(show, "premiered"));
        var item = new MediaItem
        {
            Id = $"tvmaze:tv:{id}",
            MediaType = MediaType.Series,
            Title = GetString(show, "name") ?? string.Empty,
            Overview = StripHtml(GetString(show, "summary")),
            ReleaseDate = premiered,
            Year = premiered?.Year,
            RuntimeMinutes = GetInt(show, "runtime") ?? GetInt(show, "averageRuntime"),
            OriginalLanguage = GetString(show, "language"),
            Status = GetString(show, "status"),
            Rating = show.TryGetProperty("rating", out var r) && r.ValueKind == JsonValueKind.Object ? GetDouble(r, "average") : null,
            Network = show.TryGetProperty("network", out var net) && net.ValueKind == JsonValueKind.Object ? GetString(net, "name") : null,
            PosterUrl = show.TryGetProperty("image", out var img) && img.ValueKind == JsonValueKind.Object ? GetString(img, "original") ?? GetString(img, "medium") : null,
            ExternalIds = new ExternalIds { TvMazeId = id },
            SourceCatalog = "tvmaze"
        };

        if (show.TryGetProperty("externals", out var ext) && ext.ValueKind == JsonValueKind.Object)
        {
            item.ExternalIds.ImdbId = GetString(ext, "imdb");
            item.ExternalIds.TvdbId = GetInt(ext, "thetvdb")?.ToString();
        }

        if (show.TryGetProperty("genres", out var genres) && genres.ValueKind == JsonValueKind.Array)
        {
            foreach (var g in genres.EnumerateArray())
            {
                var name = g.GetString();
                if (!string.IsNullOrWhiteSpace(name))
                {
                    item.Genres.Add(name);
                }
            }
        }

        return item;
    }

    private static string? StripHtml(string? input) =>
        string.IsNullOrWhiteSpace(input) ? null : HtmlTagRegex().Replace(input, string.Empty).Trim();

    private static string? GetString(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static int? GetInt(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var i) ? i : null;

    private static double? GetDouble(JsonElement el, string prop) =>
        el.TryGetProperty(prop, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetDouble(out var d) ? d : null;

    private static DateOnly? ParseDate(string? s) =>
        !string.IsNullOrWhiteSpace(s) && DateOnly.TryParse(s, out var d) ? d : null;

    [GeneratedRegex("<[^>]+>", RegexOptions.Compiled)]
    private static partial Regex HtmlTagRegex();
}
