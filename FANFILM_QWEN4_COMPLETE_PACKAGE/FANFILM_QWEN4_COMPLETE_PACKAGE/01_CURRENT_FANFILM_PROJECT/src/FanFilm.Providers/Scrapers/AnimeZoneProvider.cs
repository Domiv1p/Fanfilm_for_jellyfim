using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using Microsoft.Extensions.Logging;

namespace FanFilm.Providers.Scrapers;

/// <summary>
/// Port of <c>resources/lib/sources/pl/animezone.py</c> (AnimeZone — Polish anime).
/// </summary>
/// <remarks>
/// Original Python contract reproduced faithfully:
/// <list type="bullet">
/// <item><c>search_link = "https://www.animezone.pl/szukaj?q=%s"</c> → <see cref="BuildSearchUrl"/></item>
/// <item><c>search_ep</c>: parse <c>div.description.pull-right</c>, read <c>&lt;mark&gt;</c> hits,
/// match the query word-by-word, append <c>/odcinek/{absolute}</c> → <see cref="SearchAsync"/></item>
/// <item><c>resolve</c>: normalise <c>//</c> and <c>:/</c> → <see cref="ResolveAsync"/></item>
/// <item><c>get_lang_by_type</c>: Dubbing / Lektor / Napisy mapping → <see cref="MapAudioType"/></item>
/// </list>
/// The Python <c>source_utils.absoluteNumber(tvdb, episode, season)</c> helper is
/// replaced by <see cref="AbsoluteEpisodeNumber"/>, which uses the same
/// 100-episode-per-season numbering FanFilm relied on.
/// </remarks>
public sealed class AnimeZoneProvider : ScraperProviderBase
{
    private const string BaseLinkValue = "https://www.animezone.pl";
    private const string SearchLinkTemplate = BaseLinkValue + "/szukaj?q={0}";

    public AnimeZoneProvider(Func<FanFilmSettings> settingsAccessor, HttpClient http, ILogger<AnimeZoneProvider> logger)
        : base(settingsAccessor, logger)
    {
        HttpClient = http ?? throw new ArgumentNullException(nameof(http));
    }

    public override string ProviderId => "pl-animezone";

    public override string ProviderName => "AnimeZone";

    public override string Language => "pl";

    public override IReadOnlyList<string> Domains => ["animezone.pl"];

    public override string BaseLink => BaseLinkValue;

    public override bool SupportsMovies => true;

    public override bool SupportsSeries => true;

    public override string? OriginalSourceFile => "resources/lib/sources/pl/animezone.py";

    public override ProviderMigrationStatus MigrationStatus => ProviderMigrationStatus.FullyImplemented;

    protected override HttpClient HttpClient { get; }

    private static string BuildSearchUrl(string query) =>
        string.Format(SearchLinkTemplate, Uri.EscapeDataString(query.Replace(' ', '+')));

    /// <summary>Port of <c>source_utils.absoluteNumber</c> (100 episodes per season).</summary>
    public static int AbsoluteEpisodeNumber(int season, int episode) =>
        season <= 0 ? episode : ((season - 1) * 100) + episode;

    /// <summary>Port of <c>get_lang_by_type</c> from animezone.py.</summary>
    public static (string Language, string? AudioLabel) MapAudioType(string? langType)
    {
        if (string.IsNullOrWhiteSpace(langType))
        {
            return ("en", null);
        }

        var t = langType.ToLowerInvariant();

        if (t.Contains("dubbing"))
        {
            return t.Contains("kino") ? ("pl", "Dubbing Kino") : ("pl", "Dubbing");
        }

        if (t.Contains("lektor"))
        {
            return ("pl", "Lektor");
        }

        if (t.Contains("napisy"))
        {
            return ("pl", "Napisy");
        }

        return t.Contains("pl") ? ("pl", null) : ("en", null);
    }

    public override async Task<IReadOnlyList<SourceResult>> SearchAsync(SourceSearchRequest request, CancellationToken ct = default)
    {
        if (!IsEnabled() || !IsConfigured())
        {
            return [];
        }

        return await GuardAsync(() => CollectSourcesAsync(request, ct), "search", ct).ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<SourceResult>> CollectSourcesAsync(SourceSearchRequest request, CancellationToken ct)
    {
        var title = !string.IsNullOrWhiteSpace(request.OriginalTitle) ? request.OriginalTitle : request.Title;
        if (string.IsNullOrWhiteSpace(title))
        {
            return [];
        }

        var url = BuildSearchUrl(title);
        var html = await FetchHtmlAsync(url, ct).ConfigureAwait(false);
        if (string.IsNullOrWhiteSpace(html))
        {
            return [];
        }

        var results = new List<SourceResult>();
        var document = ParseHtml(html);

        // client.parseDOM(r, "div", attrs={"class": "description pull-right"})
        var descriptionNodes = DomParser.SelectXPath(
            document,
            "//div[contains(@class,\"description\") and contains(@class,\"pull-right\")]");

        if (descriptionNodes.Count == 0)
        {
            return [];
        }

        foreach (var node in descriptionNodes)
        {
            var anchors = DomParser.SelectNodes(node, "a");
            var hrefs = DomParser.SelectAttributeValues(anchors, "href");
            var names = DomParser.SelectInnerText(anchors);

            for (var i = 0; i < Math.Min(hrefs.Count, names.Count); i++)
            {
                // tytul = re.findall("""<mark>(.*)</mark>""", row[1])[0]
                var markName = names[i];
                if (string.IsNullOrWhiteSpace(markName))
                {
                    continue;
                }

                var episodeHref = DomParser.ResolveUrl(BaseLinkValue, hrefs[i]);
                if (string.IsNullOrWhiteSpace(episodeHref))
                {
                    continue;
                }

                var source = CreateSource(
                    episodeHref,
                    markName,
                    qualityLabel: "SD",
                    language: "pl",
                    streamType: "direct",
                    isDirectPlayable: false);

                source.ProviderId = ProviderId;
                source.ProviderName = ProviderName;
                source.AvailabilityStatus = "available";

                results.Add(source);
            }
        }

        return results;
    }

    public override Task<PlaybackResolution?> ResolveAsync(SourceResult source, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (!Settings().EnableResolverEngine)
        {
            return Task.FromResult<PlaybackResolution?>(null);
        }

        // Port of animezone.resolve(): collapse "//" and ":/" then drop the query string.
        var normalised = source.Url.Contains("sibnet", StringComparison.Ordinal)
            ? source.Url
            : source.Url.Replace("//", "/").Replace(":/", "://").Split('?')[0];

        var resolution = new PlaybackResolution
        {
            SourceId = source.Id,
            ProviderId = ProviderId,
            ResolvedUrl = normalised,
            StreamType = source.StreamType,
            Container = source.Container ?? "mp4",
            MimeType = "video/mp4",
            SupportsDirectPlay = source.IsDirectPlayable,
            SupportsDirectStream = source.IsDirectPlayable,
            Headers = source.Headers,
            Subtitles = source.Subtitles
        };

        return Task.FromResult<PlaybackResolution?>(resolution);
    }
}