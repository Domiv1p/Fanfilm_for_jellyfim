using System.Net;
using System.Text;
using System.Text.Json;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using FanFilm.Metadata;
using FanFilm.Providers;
using Xunit;

namespace FanFilm.Tests.Unit;

public sealed class FullEcosystemTests
{
    private static readonly HashSet<string> ValidStatuses =
    [
        "MIGRATED_AND_TESTED",
        "MIGRATED_BUT_NOT_TESTED",
        "PARTIALLY_MIGRATED",
        "BLOCKED_LEGAL",
        "BLOCKED_TECHNICAL",
        "UNAVAILABLE_EXTERNAL_SERVICE",
        "NEEDS_AUTHENTICATION",
        "NEEDS_USER_CONFIGURATION",
        "OBSOLETE",
        "DUPLICATE_ALIAS"
    ];

    [Fact]
    public void CanonicalInventory_LoadsAll419EntriesWithValidStatusesAndMatchesCoverage()
    {
        var entries = CanonicalInventoryLoader.GetAll();
        var coverage = CanonicalInventoryLoader.GetCoverage();

        Assert.Equal(419, entries.Count);
        Assert.Equal(entries.Count, coverage.TotalUniqueEntries);
        Assert.Equal(entries.Count, coverage.StatusCounts.Values.Sum());
        Assert.Equal(entries.Count, coverage.CategoryCounts.Values.Sum());

        foreach (var e in entries)
        {
            Assert.False(string.IsNullOrWhiteSpace(e.Id));
            Assert.False(string.IsNullOrWhiteSpace(e.Reason));
            Assert.NotEmpty(e.OriginalFiles);
            Assert.Contains(e.MigrationStatus, ValidStatuses);
        }

        // Verify unique IDs
        Assert.Equal(entries.Count, entries.Select(e => e.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        // Verify all 33 MIGRATED_AND_TESTED entries map to real non-empty Jellyfin targets
        foreach (var m in entries.Where(e => e.MigrationStatus == "MIGRATED_AND_TESTED"))
        {
            Assert.False(string.IsNullOrWhiteSpace(m.JellyfinTarget));
            Assert.NotEqual("None", m.JellyfinTarget);
        }
    }

    [Fact]
    public async Task AniListClient_ParsesGraphQlAndHandlesErrorsAndEmpty()
    {
        var okHandler = new StubHandler(_ => JsonResp("""
        {
          "data": {
            "Page": {
              "pageInfo": { "currentPage": 1, "lastPage": 5, "total": 100 },
              "media": [
                {
                  "id": 1535,
                  "title": { "english": "Death Note", "romaji": "Death Note", "native": "デスノート" },
                  "description": "<i>A high school student discovers a notebook.</i>",
                  "seasonYear": 2006,
                  "averageScore": 84,
                  "genres": ["Mystery", "Supernatural"],
                  "status": "FINISHED",
                  "coverImage": { "large": "https://s4.anilist.co/cover.jpg" },
                  "bannerImage": "https://s4.anilist.co/banner.jpg"
                }
              ]
            }
          }
        }
        """));

        var client = new AniListClient(new HttpClient(okHandler));
        var page = await client.SearchAnimeAsync("Death Note");
        Assert.Single(page.Items);
        Assert.Equal("Death Note", page.Items[0].Title);
        Assert.Equal(8.4, page.Items[0].Rating);
        Assert.Equal("A high school student discovers a notebook.", page.Items[0].Overview);

        var errClient = new AniListClient(new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.InternalServerError))));
        var errPage = await errClient.GetTrendingAnimeAsync();
        Assert.Empty(errPage.Items);
        Assert.Contains("500", errPage.StatusMessage);
    }

    [Fact]
    public async Task TheXemClient_ParsesMappingsAndHandlesEmptyInput()
    {
        var handler = new StubHandler(_ => JsonResp("""
        {
          "result": "success",
          "data": [
            { "tvdb": { "season": 1, "episode": 1 }, "scene": { "season": 1, "episode": 1 } },
            { "tvdb": { "season": 2, "episode": 1 }, "scene": { "season": 1, "episode": 14 } }
          ]
        }
        """));

        var client = new TheXemClient(new HttpClient(handler));
        Assert.Empty(await client.GetMappingsAsync(""));

        var maps = await client.GetMappingsAsync("73244");
        Assert.Equal(2, maps.Count);
        Assert.Equal(14, maps[1].TargetEpisode);
    }

    [Fact]
    public async Task SubtitlesService_ParsesResultsAndHandlesMissingKeyOrUnauthorized()
    {
        var okClient = new SubtitlesService(new HttpClient(new StubHandler(_ => JsonResp("""
        {
          "data": [
            { "attributes": { "language": "pl", "release": "Movie.2020.1080p", "url": "https://subs.example/pl.srt" } }
          ]
        }
        """))));

        Assert.Empty(await okClient.SearchOpenSubtitlesAsync("", "Movie"));
        var tracks = await okClient.SearchOpenSubtitlesAsync("user-key", "Movie", "pl");
        Assert.Single(tracks);
        Assert.Equal("pl", tracks[0].Language);

        var unauthClient = new SubtitlesService(new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized))));
        Assert.Empty(await unauthClient.SearchOpenSubtitlesAsync("bad-key", "Movie"));
    }

    [Fact]
    public void TrailerService_NormalizesIdsAndBlocksUnsafeUrls()
    {
        Assert.Equal("https://www.youtube.com/watch?v=aqz-KE-bpKQ", TrailerService.NormalizeYouTubeTrailerUrl("aqz-KE-bpKQ"));
        Assert.Equal("https://youtu.be/aqz-KE-bpKQ", TrailerService.NormalizeYouTubeTrailerUrl("https://youtu.be/aqz-KE-bpKQ"));
        Assert.Null(TrailerService.NormalizeYouTubeTrailerUrl("https://evil.example/payload"));
        Assert.Null(TrailerService.NormalizeYouTubeTrailerUrl("javascript:alert(1)"));
        Assert.Contains("Big%20Buck%20Bunny%202008%20trailer", TrailerService.BuildTrailerSearchUrl("Big Buck Bunny", 2008));
    }

    [Fact]
    public async Task TraktClient_HandlesMissingKeyAuthFailureAndValidList()
    {
        var okClient = new TraktClient(new HttpClient(new StubHandler(_ => JsonResp("""
        [
          {
            "movie": {
              "title": "Inception",
              "year": 2010,
              "overview": "Dream heist.",
              "rating": 8.8,
              "ids": { "trakt": 16662, "tmdb": 27205, "imdb": "tt1375666" }
            }
          }
        ]
        """))));

        Assert.Null(await okClient.GetListAsync("", "trending", MediaType.Movie, 1));
        var page = await okClient.GetListAsync("client-id", "trending", MediaType.Movie, 1);
        Assert.NotNull(page);
        Assert.Single(page!.Items);
        Assert.Equal("27205", page.Items[0].ExternalIds.TmdbId);

        var unauth = new TraktClient(new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Unauthorized))));
        Assert.Null(await unauth.GetListAsync("bad-id", "trending", MediaType.Movie, 1));
    }

    [Fact]
    public async Task CustomFeedSourceProvider_RejectsSsrfAndHandlesEmptyOrMalformedJson()
    {
        var settings = new FanFilmSettings
        {
            EnableCustomFeedProvider = true,
            CustomFeedUrls = ["https://93.184.216.34/bad.json"]
        };
        var provider = new CustomFeedSourceProvider(
            new HttpClient(new StubHandler(_ => JsonResp("""{ "items": [{ "title": "Loopback", "url": "http://127.0.0.1/secret.mp4" }] }"""))),
            new CacheService(),
            () => settings);

        var results = await provider.SearchAsync(new SourceSearchRequest("Loopback", MediaType.Movie));
        Assert.Empty(results); // SSRF item URL filtered out!

        var malformedProvider = new CustomFeedSourceProvider(
            new HttpClient(new StubHandler(_ => JsonResp("{ not-json "))),
            new CacheService(),
            () => settings);
        await Assert.ThrowsAnyAsync<JsonException>(() =>
            malformedProvider.SearchAsync(new SourceSearchRequest("Any", MediaType.Movie)));
    }

    private static HttpResponseMessage JsonResp(string json) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(json, Encoding.UTF8, "application/json")
    };

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> fn) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(fn(request));
    }
}
