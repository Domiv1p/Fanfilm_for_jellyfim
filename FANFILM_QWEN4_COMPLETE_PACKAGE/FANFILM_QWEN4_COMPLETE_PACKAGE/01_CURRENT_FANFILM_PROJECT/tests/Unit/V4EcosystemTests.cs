using System.Net;
using System.Text;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using FanFilm.Metadata;
using Xunit;

namespace FanFilm.Tests.Unit;

public sealed class V4EcosystemTests
{
    [Fact]
    public void ReleaseInfoParser_ExtractsQualityCodecsHdrPolishAudioAndNeverFabricates()
    {
        var p1 = ReleaseInfoParser.Parse("Dune.Part.Two.2024.2160p.DV.HDR10+.HEVC.Atmos.PL.LEKTOR.mkv");
        Assert.Equal(SourceQuality.UHD4K, p1.Quality);
        Assert.Equal("2160p", p1.QualityLabel);
        Assert.Equal("hevc", p1.VideoCodec);
        Assert.Equal("atmos", p1.AudioCodec);
        Assert.Equal("PL Lektor", p1.AudioLabel);
        Assert.Equal("Dolby Vision", p1.DynamicRange);
        Assert.Equal("mkv", p1.Container);
        Assert.Equal(2024, p1.Year);

        var p2 = ReleaseInfoParser.Parse("Dark.S02E05.1080p.x264.AAC.DUBBING.PL.mp4");
        Assert.Equal(SourceQuality.FullHD1080, p2.Quality);
        Assert.Equal("h264", p2.VideoCodec);
        Assert.Equal("aac", p2.AudioCodec);
        Assert.Equal("PL Dubbing", p2.AudioLabel);
        Assert.Equal(2, p2.Season);
        Assert.Equal(5, p2.Episode);

        var p3 = ReleaseInfoParser.Parse("mystery_file");
        Assert.Equal(SourceQuality.Unknown, p3.Quality);
        Assert.Null(p3.VideoCodec);
        Assert.Null(p3.AudioCodec);
        Assert.Null(p3.AudioLabel);
        Assert.Null(p3.Container);
    }

    [Theory]
    [InlineData("https://example.org/video/movie.mp4", MediaUrlCategory.DirectMedia, true, false)]
    [InlineData("https://cdn.example.org/live/master.m3u8", MediaUrlCategory.HlsManifest, true, false)]
    [InlineData("https://vimeo.com/76979871", MediaUrlCategory.OfficialOEmbed, false, true)]
    [InlineData("https://archive.org/download/sample/sample.mp4", MediaUrlCategory.InternetArchive, true, false)]
    [InlineData("file:///etc/passwd", MediaUrlCategory.Invalid, false, false)]
    [InlineData("https://example.org/page", MediaUrlCategory.UnknownHttp, false, false)]
    public void MediaHostClassifier_ClassifiesLawfulUrlPatterns(string url, MediaUrlCategory expected, bool direct, bool oembed)
    {
        var c = MediaHostClassifier.Classify(url);
        Assert.Equal(expected, c.Category);
        Assert.Equal(direct, c.SupportsDirectPlayback);
        Assert.Equal(oembed, c.SupportsOfficialOEmbed);
    }

    [Fact]
    public async Task ConnectionTestService_ReportsKeylessAndRedactsCredentials()
    {
        var handler = new StubHandler(req =>
        {
            var u = req.RequestUri!.ToString();
            if (u.Contains("api.themoviedb.org", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.Unauthorized);
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{}", Encoding.UTF8, "application/json") };
        });

        var svc = new ConnectionTestService(new HttpClient(handler));
        var results = await svc.TestAllAsync(new FanFilmSettings { TmdbApiKey = "SECRETKEY9999" });

        Assert.Equal(6, results.Count);
        var tmdb = results.Single(r => r.Service == "TMDb");
        Assert.True(tmdb.Configured);
        Assert.False(tmdb.Authenticated);
        Assert.Equal(401, tmdb.HttpStatusCode);
        Assert.Equal("****9999", tmdb.RedactedCredential);
        Assert.DoesNotContain("SECRETKEY9999", tmdb.Message);

        var tvmaze = results.Single(r => r.Service == "TVMaze");
        Assert.True(tvmaze.Reachable);
        Assert.True(tvmaze.Authenticated);

        var trakt = results.Single(r => r.Service == "Trakt");
        Assert.False(trakt.Configured);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> fn) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(fn(request));
    }
}
