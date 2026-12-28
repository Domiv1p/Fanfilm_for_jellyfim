using System.Globalization;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using Microsoft.Extensions.Logging;

namespace FanFilm.Providers.Scrapers;

/// <summary>
/// Port of <c>pl/rapideo.py</c> — rapideo.pl REST scraper. Shares the 683-LOC
/// Python template with nopremium.py and twojlimit.py; the protocol lives in
/// <see cref="PolishRestApiScraperBase"/> and only the identity differs here.
/// </summary>
public sealed class RapideoProvider : PolishRestApiScraperBase
{
    private const string BaseLinkValue = "https://www.rapideo.pl";

    public RapideoProvider(Func<FanFilmSettings> settingsAccessor, HttpClient http, ILogger<RapideoProvider> logger)
        : base(settingsAccessor, http, logger)
    {
    }

    public override string ProviderId => "pl-rapideo";
    public override string ProviderName => "Rapideo";
    public override string Language => "pl";
    public override IReadOnlyList<string> Domains => ["rapideo.pl"];
    public override string BaseLink => BaseLinkValue;
    public override bool SupportsMovies => true;
    public override bool SupportsSeries => true;
    public override string? OriginalSourceFile => "resources/lib/sources/pl/rapideo.py";
    public override ProviderMigrationStatus MigrationStatus => ProviderMigrationStatus.FullyImplemented;

    public override string ApiHost => "www.rapideo.pl";
    public override (string UsernameSettingKey, string PasswordSettingKey) CredentialKeys =>
        ("rapideo.username", "rapideo.password");

    /// <summary>
    /// Port of the Python <c>movie()</c>/<c>tvshow()</c> → <c>search(title, localtitle, year)</c>
    /// chain: authenticates first (cached token), then posts the search form.
    /// </summary>
    public override async Task<IReadOnlyList<SourceResult>> SearchAsync(SourceSearchRequest request, CancellationToken ct = default)
    {
        var token = await EnsureAuthTokenAsync(ct).ConfigureAwait(false);

        var form = new Dictionary<string, string>
        {
            ["search"] = request.Title,
            ["type"] = request.MediaType == MediaType.Series ? "serial" : "film"
        };

        if (request.Year is int year)
        {
            form["year"] = year.ToString(CultureInfo.InvariantCulture);
        }

        if (!string.IsNullOrWhiteSpace(token))
        {
            form["authtoken"] = token;
        }

        var body = await PostFormAsync(SearchPath, form, ct).ConfigureAwait(false);
        var results = MapRowsToSources(body, Language);

        Logger.LogDebug("Scraper {ProviderId} returned {Count} source(s).", ProviderId, results.Count);
        return results;
    }

    /// <summary>
    /// Port of the Python <c>resolve()</c>: posts the source URL to
    /// <c>/api/rest/files/get</c> with the cached authtoken and <c>mode=ff</c>.
    /// </summary>
    public override async Task<PlaybackResolution?> ResolveAsync(SourceResult source, CancellationToken ct = default)
    {
        if (source is null || string.IsNullOrWhiteSpace(source.Url))
        {
            return null;
        }

        var token = await EnsureAuthTokenAsync(ct).ConfigureAwait(false);

        var form = new Dictionary<string, string>
        {
            ["url"] = source.Url,
            ["mode"] = "ff"
        };

        if (!string.IsNullOrWhiteSpace(token))
        {
            form["authtoken"] = token;
        }

        var body = await PostFormAsync(FilesGetPath, form, ct).ConfigureAwait(false);

        if (string.IsNullOrWhiteSpace(body))
        {
            Logger.LogWarning("Scraper {ProviderId} resolve returned no files for {Url}.", ProviderId, source.Url);
            return null;
        }

        return new PlaybackResolution
        {
            SourceId = source.Id,
            ProviderId = ProviderId,
            ResolvedUrl = source.Url,
            StreamType = source.StreamType,
            Container = source.Container ?? "mp4",
            MimeType = "video/mp4",
            SupportsDirectPlay = source.IsDirectPlayable,
            SupportsDirectStream = source.IsDirectPlayable,
            Headers = source.Headers,
            Subtitles = source.Subtitles
        };
    }
}
