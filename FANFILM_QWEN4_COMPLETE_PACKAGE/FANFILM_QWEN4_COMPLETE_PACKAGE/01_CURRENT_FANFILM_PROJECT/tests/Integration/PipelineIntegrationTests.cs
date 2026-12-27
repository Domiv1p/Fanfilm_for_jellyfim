using System.Net;
using System.Text;
using FanFilm.Catalog;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using FanFilm.Metadata;
using FanFilm.Playback;
using FanFilm.Providers;
using FanFilm.Search;
using Xunit;

namespace FanFilm.Tests.Integration;

public sealed class PipelineIntegrationTests
{
    [Fact]
    public async Task EndToEnd_Search_Catalog_CustomFeed_TvSeries_Resolve_Pipeline()
    {
        var handler = new MockHttpHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            if (url.Contains("api.themoviedb.org/3/search/movie", StringComparison.Ordinal))
            {
                return JsonResponse("""
                {
                  "page": 1,
                  "total_pages": 1,
                  "total_results": 1,
                  "results": [
                    {
                      "id": 10378,
                      "title": "Big Buck Bunny",
                      "original_title": "Big Buck Bunny",
                      "overview": "Animated short movie.",
                      "release_date": "2008-04-10",
                      "vote_average": 6.5,
                      "vote_count": 500,
                      "poster_path": "/bbb.jpg"
                    }
                  ]
                }
                """);
            }

            if (url.Contains("api.tvmaze.com/search/shows", StringComparison.Ordinal))
            {
                return JsonResponse("""
                [
                  {
                    "show": {
                      "id": 82,
                      "name": "Game of Thrones",
                      "language": "English",
                      "genres": ["Drama", "Fantasy"],
                      "premiered": "2011-04-17",
                      "summary": "<p>Seven noble families fight.</p>",
                      "rating": { "average": 8.9 },
                      "externals": { "imdb": "tt0944947", "thetvdb": 121361 }
                    }
                  }
                ]
                """);
            }

            if (url.Contains("api.tvmaze.com/shows/82/seasons", StringComparison.Ordinal))
            {
                return JsonResponse("""
                [{ "number": 1, "name": "Season 1", "episodeOrder": 10, "premiereDate": "2011-04-17" }]
                """);
            }

            if (url.Contains("api.tvmaze.com/shows/82/episodes", StringComparison.Ordinal))
            {
                return JsonResponse("""
                [{ "id": 1, "season": 1, "number": 1, "name": "Winter Is Coming", "airdate": "2011-04-17", "runtime": 62 }]
                """);
            }

            if (url.Contains("93.184.216.34/feed.m3u", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        "#EXTM3U\n#EXTINF:-1,Big Buck Bunny HLS\nhttps://93.184.216.34/bbb/master.m3u8\n",
                        Encoding.UTF8,
                        "application/x-mpegURL")
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var http = new HttpClient(handler);
        var cache = new CacheService();
        var settings = new FanFilmSettings
        {
            TmdbApiKey = "test-key",
            EnableDemoCatalog = true,
            EnableCustomFeedProvider = true,
            CustomFeedUrls = ["https://93.184.216.34/feed.m3u"]
        };
        Func<FanFilmSettings> getSettings = () => settings;

        var meta = new MetadataService(new TmdbClient(http), new TvMazeClient(http), new TraktClient(http), cache, getSettings);
        var search = new SearchService(meta, new SearchHistoryStore());
        var catalog = new CatalogService(meta, () => OpenMediaCatalogProvider.Catalog.Select(x => x.Item).ToList(), demoEnabled: () => settings.EnableDemoCatalog);

        // 1. Movie search via TMDb
        var mvPage = await search.SearchAsync(new SearchQuery { Query = "Big Buck Bunny", MediaType = MediaType.Movie });
        Assert.Single(mvPage.Items);
        Assert.Equal("10378", mvPage.Items[0].ExternalIds.TmdbId);

        // 2. Keyless TVMaze search + seasons + episodes drilldown
        settings.TmdbApiKey = string.Empty;
        var tvPage = await search.SearchAsync(new SearchQuery { Query = "Game of Thrones", MediaType = MediaType.Series });
        Assert.Single(tvPage.Items);
        Assert.Equal("tvmaze", tvPage.Source);
        var seasons = await catalog.GetSeasonsAsync(tvPage.Items[0].Id);
        Assert.Single(seasons);
        var episodes = await catalog.GetEpisodesAsync(tvPage.Items[0].Id, 1);
        Assert.Single(episodes);
        Assert.Equal("Winter Is Coming", episodes[0].Name);

        // 3. Demo catalog is separated and gated by EnableDemoCatalog
        var demoOn = await catalog.GetCatalogAsync("demo", MediaType.Movie);
        Assert.True(demoOn.ContainsDemoData);
        Assert.Equal(4, demoOn.Items.Count);
        settings.EnableDemoCatalog = false;
        var demoOff = await catalog.GetCatalogAsync("demo", MediaType.Movie);
        Assert.Empty(demoOff.Items);

        // 4. Missing API key returns honest status message, NOT fake demo items
        var trendingMissing = await catalog.GetCatalogAsync("trending", MediaType.Movie);
        Assert.Empty(trendingMissing.Items);
        Assert.Equal("missing-api-key", trendingMissing.Source);
        Assert.NotNull(trendingMissing.StatusMessage);

        // 5. SSRF-hardened custom M3U feed + demo source aggregation + resolve
        settings.EnableDemoCatalog = true;
        var registry = new ProviderRegistry([
            new OpenMediaCatalogProvider(getSettings),
            new CustomFeedSourceProvider(http, cache, getSettings)
        ]);
        var agg = new SourceAggregator(registry, cache, getSettings);
        var playback = new PlaybackService(registry, agg);

        var sources = await agg.FindSourcesAsync(new SourceSearchRequest("Big Buck Bunny", MediaType.Movie, 2008));
        Assert.Equal(2, sources.Sources.Count);
        Assert.Contains(sources.Sources, s => s.StreamType == "hls");
        Assert.Contains(sources.Sources, s => s.StreamType == "direct");

        var resolved = await playback.ResolveBySourceIdAsync(sources.Sources[0].Id);
        Assert.NotNull(resolved);
        Assert.True(resolved!.SupportsDirectPlay);
    }

    private static HttpResponseMessage JsonResponse(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    private sealed class MockHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(responder(request));
    }
}
