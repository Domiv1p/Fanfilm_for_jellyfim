using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using FanFilm.Providers;
using FanFilm.Providers.Resolvers;
using FanFilm.Providers.Scrapers;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace FanFilm.Tests.Unit;

/// <summary>
/// Tests for the v5 scraper / resolver layer ported from the original Python
/// FanFilm sources (<c>resources/lib/sources</c> and <c>script.mrknow.urlresolver</c>).
/// </summary>
public sealed class ScraperLayerTests
{
    private static Func<FanFilmSettings> Settings(Func<FanFilmSettings>? factory = null) =>
        factory ?? (() => new FanFilmSettings());

    // ------------------------------------------------------------------
    // DomParser (port of ptw.libraries.dom_parser / client.parseDOM)
    // ------------------------------------------------------------------

    [Fact]
    public void DomParser_SelectsNodesByAttributeAndExtractsHref()
    {
        const string html = """
            <html><body>
              <div class="description pull-right">
                <a href="/odcinek/naruto/123">Naruto Shippuden 123</a>
                <a href="  /odcinek/naruto/124  ">Naruto Shippuden 124</a>
              </div>
            </body></html>
            """;

        var doc = DomParser.Parse(html);
        var nodes = DomParser.SelectXPath(doc, "//div[contains(@class,\"description\") and contains(@class,\"pull-right\")]");

        Assert.Single(nodes);

        var anchors = DomParser.SelectNodes(nodes[0], "a");
        Assert.Equal(2, anchors.Count);

        var hrefs = DomParser.SelectAttributeValues(anchors, "href");
        Assert.Equal("/odcinek/naruto/123", hrefs[0]);
        Assert.Equal("/odcinek/naruto/124", hrefs[1]);

        var names = DomParser.SelectInnerText(anchors);
        Assert.Equal("Naruto Shippuden 123", names[0]);
    }

    [Fact]
    public void DomParser_ResolvesRelativeUrlsAgainstBaseLink()
    {
        Assert.Equal(
            "https://www.animezone.pl/odcinek/1",
            DomParser.ResolveUrl("https://www.animezone.pl", "/odcinek/1"));

        Assert.Equal(
            "https://cdn.example.org/a.mp4",
            DomParser.ResolveUrl("https://www.animezone.pl", "https://cdn.example.org/a.mp4"));

        Assert.Equal(string.Empty, DomParser.ResolveUrl("https://www.animezone.pl", null));
    }

    [Theory]
    [InlineData("https://www.animezone.pl/x", true)]
    [InlineData("https://sub.animezone.pl/x", true)]
    [InlineData("https://animezone.pl.evil.com/x", false)]
    [InlineData("https://other.pl/x", false)]
    [InlineData(null, false)]
    public void DomParser_HostMatchesAny_IsSuffixAware(string? url, bool expected)
    {
        Assert.Equal(expected, DomParser.HostMatchesAny(url, ["animezone.pl"]));
    }

    [Fact]
    public void DomParser_DecodeText_CollapsesWhitespaceAndDecodesEntities()
    {
        Assert.Equal("Polon & Filmy", DomParser.DecodeText("Polon&nbsp;&amp;\n  Filmy"));
        Assert.Equal(string.Empty, DomParser.DecodeText("   "));
    }
    // ------------------------------------------------------------------
    // SourceQualityParser (port of ptw.libraries.videoquality + source_utils)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData("Movie.2019.1080p.Bluray.x264-GRP", SourceQuality.FullHD1080, "1080p")]
    [InlineData("Movie.2019.720p.WEB-DL", SourceQuality.HD720, "720p")]
    [InlineData("Movie.2019.2160p.HDR.DV.mkv", SourceQuality.UHD4K, "2160p")]
    [InlineData("Movie.2019.SD.TV-RIP", SourceQuality.SD, null)]
    public void SourceQualityParser_ExtractsResolutionAndQuality(string label, SourceQuality quality, string? qualityLabel)
    {
        var parsed = SourceQualityParser.Parse(label);

        Assert.Equal(quality, parsed.Quality);
        if (qualityLabel is not null)
        {
            Assert.Equal(qualityLabel, parsed.QualityLabel);
        }
    }

    [Fact]
    public void SourceQualityParser_ExtractsContainerCodecPolishAudioYearAndSeasonEpisode()
    {
        var parsed = SourceQualityParser.Parse("Film.2021.1080p.BluRay.x265.PL.LEKTOR.S02E05.mkv");

        Assert.Equal(SourceQuality.FullHD1080, parsed.Quality);
        Assert.Equal("mkv", parsed.Container);
        Assert.Equal("X265", parsed.Codec);
        Assert.Equal("PL LEKTOR", parsed.AudioTag);
        Assert.Equal(2021, parsed.Year);
        Assert.Equal(2, parsed.Season);
        Assert.Equal(5, parsed.Episode);
    }

    [Fact]
    public void SourceQualityParser_DetectsDolbyVisionAndHdr()
    {
        var parsed = SourceQualityParser.Parse("Film.2024.2160p.DV.HDR10+.mkv");

        Assert.True(parsed.IsDolbyVision);
        Assert.True(parsed.IsHdr);
    }

    [Theory]
    [InlineData("SD", SourceQuality.SD)]
    [InlineData("720p", SourceQuality.HD720)]
    [InlineData("1080p", SourceQuality.FullHD1080)]
    [InlineData("4K", SourceQuality.UHD4K)]
    [InlineData(null, SourceQuality.Unknown)]
    [InlineData("", SourceQuality.Unknown)]
    public void SourceQualityParser_FromLegacyQualityLabel(string? legacy, SourceQuality expected)
    {
        Assert.Equal(expected, SourceQualityParser.FromLegacyQualityLabel(legacy));
    }

    [Fact]
    public void SourceQualityParser_EmptyInput_NeverFabricatesValues()
    {
        var parsed = SourceQualityParser.Parse(null);

        Assert.Equal(SourceQuality.Unknown, parsed.Quality);
        Assert.Null(parsed.Container);
        Assert.Null(parsed.Codec);
        Assert.Null(parsed.Year);
        Assert.Null(parsed.AudioTag);
    }

    // ------------------------------------------------------------------
    // AnimeZoneProvider (port of resources/lib/sources/pl/animezone.py)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(1, 5, 5)]
    [InlineData(2, 5, 105)]
    [InlineData(3, 12, 212)]
    [InlineData(0, 7, 7)]
    public void AnimeZone_AbsoluteEpisodeNumber_MatchesSourceUtilsConvention(int season, int episode, int expected)
    {
        Assert.Equal(expected, AnimeZoneProvider.AbsoluteEpisodeNumber(season, episode));
    }

    [Theory]
    [InlineData("Lektor PL", "pl", "Lektor")]
    [InlineData("LEKTOR", "pl", "Lektor")]
    [InlineData("Dubbing Kino", "pl", "Dubbing Kino")]
    [InlineData("PL Dubbing", "pl", "Dubbing")]
    [InlineData("Napisy PL", "pl", "Napisy")]
    [InlineData("ENG", "en", null)]
    [InlineData(null, "en", null)]
    public void AnimeZone_MapAudioType_ReproducesGetLangByType(string? langType, string language, string? audioLabel)
    {
        var (gotLanguage, gotLabel) = AnimeZoneProvider.MapAudioType(langType);

        Assert.Equal(language, gotLanguage);
        Assert.Equal(audioLabel, gotLabel);
    }

    [Fact]
    public void AnimeZone_Descriptor_PreservesProvenanceAndCapabilities()
    {
        var provider = new AnimeZoneProvider(Settings(), new HttpClient(), NullLogger<AnimeZoneProvider>.Instance);
        var descriptor = provider.Descriptor;

        Assert.Equal("pl-animezone", descriptor.Id);
        Assert.Equal("AnimeZone", descriptor.Name);
        Assert.Equal("pl", descriptor.Language);
        Assert.Equal("resources/lib/sources/pl/animezone.py", descriptor.OriginalSourceFile);
        Assert.True(descriptor.IsActiveImplementation);
        Assert.True(descriptor.SupportsMovies);
        Assert.True(descriptor.SupportsSeries);
        Assert.False(descriptor.IsDemo);
        Assert.Equal(ProviderMigrationStatus.FullyImplemented, descriptor.MigrationStatus);
    }

    [Fact]
    public void AnimeZone_DisabledBySettings_ReturnsNoSources()
    {
        var provider = new AnimeZoneProvider(
            Settings(() => new FanFilmSettings { EnableLegacyScrapers = false }),
            new HttpClient(),
            NullLogger<AnimeZoneProvider>.Instance);

        Assert.False(provider.IsEnabled());

        var sources = provider.SearchAsync(new SourceSearchRequest("Naruto", MediaType.Series)).GetAwaiter().GetResult();
        Assert.Empty(sources);
    }

    [Fact]
    public async Task AnimeZone_ResolveAsync_NormalisesSlashesLikePythonResolve()
    {
        var provider = new AnimeZoneProvider(Settings(), new HttpClient(), NullLogger<AnimeZoneProvider>.Instance);

        var source = new SourceResult
        {
            ProviderId = "pl-animezone",
            Url = "https://www.animezone.pl//odcinek//naruto?token=abc",
            StreamType = "direct",
            IsDirectPlayable = false
        };

        var resolution = await provider.ResolveAsync(source);

        Assert.NotNull(resolution);
        Assert.DoesNotContain("//", resolution!.ResolvedUrl.Replace("https://", string.Empty));
        Assert.DoesNotContain("?", resolution.ResolvedUrl);
        Assert.Equal("pl-animezone", resolution.ProviderId);
    }

    [Fact]
    public async Task AnimeZone_ResolveAsync_KeepsSibnetUrlsUntouched()
    {
        var provider = new AnimeZoneProvider(Settings(), new HttpClient(), NullLogger<AnimeZoneProvider>.Instance);

        var source = new SourceResult { ProviderId = "pl-animezone", Url = "https://ibf.sibnet.pl//v//abc", StreamType = "direct" };

        var resolution = await provider.ResolveAsync(source);

        Assert.NotNull(resolution);
        Assert.Equal(source.Url, resolution!.ResolvedUrl);
    }

    // ------------------------------------------------------------------
    // ResolverEngine (port of urlresolver9 registry + choose_source)
    // ------------------------------------------------------------------

    [Fact]
    public void ResolverEngine_CataloguesResolversWithHonestStatuses()
    {
        var engine = new ResolverEngine(new HttpClient(), Settings(), NullLogger<ResolverEngine>.Instance);

        Assert.NotEmpty(engine.Resolvers);
        Assert.Contains(engine.Resolvers, r => r.Name == "vimeo" && r.MigrationStatus == ResolverMigrationStatus.ImplementedAndTested);
        Assert.Contains(engine.Resolvers, r => r.Name == "crunchyroll" && r.MigrationStatus == ResolverMigrationStatus.BlockedLegal);
        Assert.Contains(engine.Resolvers, r => r.Name == "openload" && r.MigrationStatus == ResolverMigrationStatus.NeedsReplacement);
        Assert.Contains(engine.Resolvers, r => r.Name == "veoh" && r.MigrationStatus == ResolverMigrationStatus.Unavailable);
        Assert.Contains(engine.Resolvers, r => r.Name == "alldebrid" && r.MigrationStatus == ResolverMigrationStatus.OfficialApiRequired);

        // Every catalogued resolver must carry provenance back to the original plugin.
        Assert.All(engine.Resolvers, r => Assert.StartsWith("script.mrknow.urlresolver/lib/urlresolver9/plugins/", r.OriginalSourceFile));
    }

    [Theory]
    [InlineData("https://vimeo.com/76979871", "vimeo")]
    [InlineData("https://youtu.be/abc123", "youtube")]
    [InlineData("https://www.dailymotion.com/video/x1", "dailymotion")]
    public void ResolverEngine_SelectsResolversByHost(string url, string expectedResolver)
    {
        var engine = new ResolverEngine(new HttpClient(), Settings(), NullLogger<ResolverEngine>.Instance);

        var candidates = engine.GetResolversForHost(url);

        Assert.NotEmpty(candidates);
        Assert.Equal(expectedResolver, candidates[0].Name);
    }

    [Fact]
    public void ResolverEngine_DisabledSettings_ReportDisabled()
    {
        var engine = new ResolverEngine(
            new HttpClient(),
            Settings(() => new FanFilmSettings { EnableResolverEngine = false }),
            NullLogger<ResolverEngine>.Instance);

        var outcome = engine.ResolveAsync("https://vimeo.com/76979871").GetAwaiter().GetResult();

        Assert.False(outcome.Resolved);
        Assert.Contains("disabled", outcome.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ResolverEngine_EmptyUrl_ReportsUnavailable()
    {
        var engine = new ResolverEngine(new HttpClient(), Settings(), NullLogger<ResolverEngine>.Instance);

        var outcome = await engine.ResolveAsync("   ");

        Assert.False(outcome.Resolved);
        Assert.Equal(ResolverMigrationStatus.Unavailable, outcome.Status);
    }

    [Fact]
    public async Task ResolverEngine_DirectMediaUrl_PassesThroughWithoutResolver()
    {
        var engine = new ResolverEngine(new HttpClient(), Settings(), NullLogger<ResolverEngine>.Instance);

        var outcome = await engine.ResolveAsync("https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/BigBuckBunny.mp4");

        Assert.True(outcome.Resolved);
        Assert.Equal("passthrough", outcome.ResolverName);
    }

    [Fact]
    public void FanFilmSettings_NewOptions_AreExposedInRedactedSummary()
    {
        var settings = new FanFilmSettings();

        Assert.True(settings.EnableLegacyScrapers);
        Assert.True(settings.EnableResolverEngine);
        Assert.Empty(settings.LegacyScraperOverrides);

        var properties = settings.ToRedactedSummary().GetType().GetProperties().Select(p => p.Name);
        Assert.Contains("EnableLegacyScrapers", properties);
        Assert.Contains("EnableResolverEngine", properties);
        Assert.Contains("LegacyScraperOverridesCount", properties);
    }

    // ------------------------------------------------------------------
    // PolishRestApiScraperBase (port of the 683-LOC nopremium/rapideo/twojlimit template)
    // ------------------------------------------------------------------

    [Theory]
    [InlineData(0, "0 B")]
    [InlineData(1023, "1023 B")]
    [InlineData(1024, "1 KB")]
    [InlineData(1536, "1.5 KB")]
    [InlineData(1048576, "1 MB")]
    [InlineData(1610612736, "1.5 GB")]
    public void RecalculateSize_FormatsHumanReadableBytes(long bytes, string expected)
    {
        Assert.Equal(expected, PolishRestApiScraperBase.RecalculateSize(bytes));
    }

    [Fact]
    public void NoPremiumProvider_DeclaresCorrectIdentityAndCapabilities()
    {
        var provider = new NoPremiumProvider(Settings(), new HttpClient(), NullLogger<NoPremiumProvider>.Instance);
        var descriptor = provider.Descriptor;

        Assert.Equal("pl-nopremium", descriptor.Id);
        Assert.Equal("NoPremium", descriptor.Name);
        Assert.Equal("pl", descriptor.Language);
        Assert.True(descriptor.SupportsMovies);
        Assert.True(descriptor.SupportsSeries);
        Assert.Equal("resources/lib/sources/pl/nopremium.py", descriptor.OriginalSourceFile);
        Assert.Equal("www.nopremium.pl", provider.ApiHost);
        Assert.Equal(("nopremium.username", "nopremium.password"), provider.CredentialKeys);
    }

    [Fact]
    public void RapideoProvider_DeclaresCorrectIdentityAndCapabilities()
    {
        var provider = new RapideoProvider(Settings(), new HttpClient(), NullLogger<RapideoProvider>.Instance);

        Assert.Equal("pl-rapideo", provider.Descriptor.Id);
        Assert.Equal("Rapideo", provider.Descriptor.Name);
        Assert.Equal("www.rapideo.pl", provider.ApiHost);
        Assert.Equal(("rapideo.username", "rapideo.password"), provider.CredentialKeys);
    }

    [Fact]
    public void TwojLimitProvider_DeclaresCorrectIdentityAndCapabilities()
    {
        var provider = new TwojLimitProvider(Settings(), new HttpClient(), NullLogger<TwojLimitProvider>.Instance);

        Assert.Equal("pl-twojlimit", provider.Descriptor.Id);
        Assert.Equal("TwojLimit", provider.Descriptor.Name);
        Assert.Equal("www.twojlimit.pl", provider.ApiHost);
        Assert.Equal(("twojlimit.username", "twojlimit.password"), provider.CredentialKeys);
    }

    [Fact]
    public void PolishRestApiScrapers_ShareTheSameEngineButDistinctIdentities()
    {
        var providers = new List<ISourceProvider>
        {
            new NoPremiumProvider(Settings(), new HttpClient(), NullLogger<NoPremiumProvider>.Instance),
            new RapideoProvider(Settings(), new HttpClient(), NullLogger<RapideoProvider>.Instance),
            new TwojLimitProvider(Settings(), new HttpClient(), NullLogger<TwojLimitProvider>.Instance)
        };

        // Each keeps its own host, setting keys and provenance…
        Assert.Distinct(providers.Select(p => p.Descriptor.Id));
        Assert.Distinct(providers.Select(p => p.Descriptor.OriginalSourceFile));
        Assert.Distinct(providers.Select(p => ((PolishRestApiScraperBase)p).ApiHost));
        Assert.Distinct(providers.Select(p => ((PolishRestApiScraperBase)p).CredentialKeys));

        // …while sharing one language, capability set and the single Python template.
        Assert.All(providers, p => Assert.Equal("pl", p.Descriptor.Language));
        Assert.All(providers, p => Assert.True(p.Descriptor.SupportsMovies));
        Assert.All(providers, p => Assert.All(((PolishRestApiScraperBase)p).Domains, d => Assert.EndsWith(".pl", d)));
    }

    [Fact]
    public void FanFilmSettings_LegacyScraperCredentials_AreExposedInSummary()
    {
        var settings = new FanFilmSettings();
        settings.LegacyScraperCredentials["nopremium.username"] = "user@example.com";

        Assert.Single(settings.LegacyScraperCredentials);

        var properties = settings.ToRedactedSummary().GetType().GetProperties().Select(p => p.Name);
        Assert.Contains("LegacyScraperCredentialsCount", properties);
    }
}
