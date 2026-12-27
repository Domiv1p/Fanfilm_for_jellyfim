using System.Net;
using System.Text;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using FanFilm.Playback;
using FanFilm.Providers;
using Xunit;

namespace FanFilm.Tests.Unit;

public sealed class SecurityAndV2Tests
{
    [Theory]
    [InlineData("http://127.0.0.1/feed.m3u", false)]
    [InlineData("http://localhost:8096/System/Info", false)]
    [InlineData("http://169.254.169.254/latest/meta-data/", false)]
    [InlineData("http://10.0.0.5/internal.json", false)]
    [InlineData("http://192.168.1.1/router", false)]
    [InlineData("http://172.16.0.10/secret", false)]
    [InlineData("http://[::1]/loopback", false)]
    [InlineData("file:///etc/passwd", false)]
    [InlineData("ftp://example.com/file.mp4", false)]
    [InlineData("https://user:pass@example.com/feed.json", false)]
    [InlineData("https://93.184.216.34/feed.json", true)]
    public void UrlSecurityValidator_BlocksSsrfVectors(string url, bool expectedAllowed)
    {
        var allowed = UrlSecurityValidator.IsPublicHttpUrl(url, allowlistedHosts: null, resolveDns: false, out _, out _);
        Assert.Equal(expectedAllowed, allowed);
    }

    [Fact]
    public void UrlSecurityValidator_AllowlistOverridesPrivateHostAndRedactsTokens()
    {
        var allowed = UrlSecurityValidator.IsPublicHttpUrl(
            "http://my-nas.local/feed.m3u",
            allowlistedHosts: ["my-nas.local"],
            resolveDns: false,
            out _,
            out _);
        Assert.True(allowed);

        var redacted = UrlSecurityValidator.RedactUrlQueryTokens("https://example.org/stream?token=SECRET123");
        Assert.Equal("https://example.org/stream?[redacted]", redacted);
        Assert.DoesNotContain("SECRET123", redacted);
    }

    [Fact]
    public async Task HttpRetryHelper_BlocksRedirectToLoopbackAndOversizedPayload()
    {
        var redirectHandler = new StubHandler(req =>
        {
            if (req.RequestUri!.Host == "93.184.216.34")
            {
                var r = new HttpResponseMessage(HttpStatusCode.Redirect);
                r.Headers.Location = new Uri("http://127.0.0.1/secret");
                return r;
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("secret") };
        });

        using var redirectClient = new HttpClient(redirectHandler);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            HttpRetryHelper.GetStringSafeWithRedirectsAsync(redirectClient, "https://93.184.216.34/start"));

        var bigHandler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(new string('A', 4096), Encoding.UTF8, "text/plain")
        });
        using var bigClient = new HttpClient(bigHandler);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            HttpRetryHelper.GetStringSafeWithRedirectsAsync(bigClient, "https://93.184.216.34/big", maxBytes: 1024));
    }

    [Fact]
    public void UserStateService_IsolatesUsersAndSanitizesPathTraversal()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"fanfilm-users-{Guid.NewGuid():N}");
        try
        {
            var state = new UserStateService(dir);
            state.GetHistory("alice").Record("Dark", MediaType.Series);
            state.GetHistory("bob").Record("Matrix", MediaType.Movie);
            state.GetFavorites("alice").AddOrUpdate(new MediaItem { Id = "m1", Title = "Alice Movie" });

            Assert.Single(state.GetHistory("alice").GetAll());
            Assert.Equal("Dark", state.GetHistory("alice").GetAll()[0].Query);
            Assert.Single(state.GetHistory("bob").GetAll());
            Assert.Equal("Matrix", state.GetHistory("bob").GetAll()[0].Query);
            Assert.Empty(state.GetFavorites("bob").GetAll());

            var safe = UserStateService.SanitizeUserKey("../../etc/passwd");
            Assert.DoesNotContain("/", safe);
            Assert.DoesNotContain("..", safe);
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }
        }
    }

    [Fact]
    public void LibraryExportService_ExportsTvShowSeasonSpecialsAndEpisodeNfo()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"fanfilm-tv-strm-{Guid.NewGuid():N}");
        try
        {
            var exporter = new LibraryExportService(() => new FanFilmSettings { StrmExportPath = dir, AutoCreateNfoFiles = true });
            var show = new MediaItem
            {
                Title = "Dark",
                Year = 2017,
                Overview = "Time travel mystery.",
                Genres = ["Sci-Fi", "Drama"],
                ExternalIds = new ExternalIds { TvdbId = "332331" }
            };
            var res = new PlaybackResolution { ResolvedUrl = "https://example.org/dark-s00e01.mp4" };

            var export = exporter.ExportEpisode(show, 0, 1, "Behind the Scenes", res, "Making of Dark.");
            Assert.True(export.Success);
            Assert.Contains("Specials", export.StrmPath);
            Assert.True(File.Exists(export.StrmPath));
            Assert.True(File.Exists(export.NfoPath));
            Assert.True(File.Exists(Path.Combine(dir, "Shows", "Dark (2017)", "tvshow.nfo")));
            Assert.Contains("<season>0</season>", File.ReadAllText(export.NfoPath!));
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }
        }
    }

    [Fact]
    public async Task LocalLibrarySourceProvider_DetectsSidecarSubtitles()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"fanfilm-subs-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(dir);
            await File.WriteAllTextAsync(Path.Combine(dir, "Sintel (2010) 1080p.mp4"), "video");
            await File.WriteAllTextAsync(Path.Combine(dir, "Sintel (2010) 1080p.pl.srt"), "1\n00:00:01,000 --> 00:00:02,000\nCześć");

            var provider = new LocalLibrarySourceProvider(() => new FanFilmSettings
            {
                EnableLocalLibraryProvider = true,
                LocalLibraryPaths = [dir]
            });

            var found = await provider.SearchAsync(new SourceSearchRequest("Sintel", MediaType.Movie, 2010));
            Assert.Single(found);
            Assert.Single(found[0].Subtitles);
            Assert.Equal("pl", found[0].Subtitles[0].Language);
            Assert.Equal("srt", found[0].Subtitles[0].Format);
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }
        }
    }

    [Fact]
    public async Task InternetArchiveProvider_ParsesSearchAndResolvesMp4WithNoFakeCodec()
    {
        var handler = new StubHandler(req =>
        {
            var url = req.RequestUri!.ToString();
            if (url.Contains("advancedsearch.php", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""
                    {
                      "response": {
                        "numFound": 1,
                        "docs": [{ "identifier": "sample_classic", "title": "Sample Classic", "year": 1955, "description": "Classic film." }]
                      }
                    }
                    """, Encoding.UTF8, "application/json")
                };
            }

            if (url.Contains("/metadata/sample_classic", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent("""
                    {
                      "files": [
                        { "name": "sample_classic.mp4", "size": "12345678" },
                        { "name": "sample_classic.srt", "size": "1234" }
                      ]
                    }
                    """, Encoding.UTF8, "application/json")
                };
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var provider = new InternetArchiveProvider(
            new HttpClient(handler),
            new CacheService(),
            () => new FanFilmSettings { EnableInternetArchiveProvider = true });

        var page = await provider.BrowseMoviesAsync("Sample Classic");
        Assert.Single(page.Items);
        Assert.False(page.ContainsDemoData);

        var sources = await provider.SearchAsync(new SourceSearchRequest("Sample Classic", MediaType.Movie, 1955));
        Assert.Single(sources);
        Assert.Null(sources[0].Codec);
        Assert.Equal(12345678, sources[0].FileSizeBytes);
        Assert.Single(sources[0].Subtitles);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> fn) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(fn(request));
    }
}
