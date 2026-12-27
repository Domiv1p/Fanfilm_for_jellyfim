using System.Net;
using System.Text;
using FanFilm.Metadata;
using FanFilm.Providers;
using Xunit;

namespace FanFilm.Tests.Unit;

public sealed class OfficialOEmbedResolverTests
{
    [Theory]
    [InlineData("https://vimeo.com/76979871", "vimeo")]
    [InlineData("https://www.dailymotion.com/video/x84sh87", "dailymotion")]
    [InlineData("https://dai.ly/x84sh87", "dailymotion")]
    [InlineData("https://www.youtube.com/watch?v=aqz-KE-bpKQ", "youtube")]
    [InlineData("https://youtu.be/aqz-KE-bpKQ", "youtube")]
    [InlineData("https://evil.example/video/123", null)]
    [InlineData("javascript:alert(1)", null)]
    public void GetOEmbedEndpoint_MapsOnlyOfficialSupportedHosts(string url, string? expectedProvider)
    {
        var (provider, endpoint) = OfficialOEmbedResolver.GetOEmbedEndpoint(url);
        Assert.Equal(expectedProvider, provider);
        if (expectedProvider is null)
        {
            Assert.Null(endpoint);
        }
        else
        {
            Assert.NotNull(endpoint);
            Assert.StartsWith("https://", endpoint, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task ResolveAsync_ParsesVimeoAndDailymotionAndHandlesErrors()
    {
        var handler = new StubHandler(req =>
        {
            var u = req.RequestUri!.ToString();
            if (u.Contains("vimeo.com/api/oembed.json", StringComparison.Ordinal))
            {
                return JsonResp("""
                { "title": "The New Vimeo Player", "author_name": "Vimeo Staff", "thumbnail_url": "https://i.vimeocdn.com/video/1.jpg", "width": 640, "height": 360 }
                """);
            }

            if (u.Contains("dailymotion.com/services/oembed", StringComparison.Ordinal))
            {
                return JsonResp("""
                { "title": "DM Sample", "author_name": "Dailymotion", "thumbnail_url": "https://s1.dmcdn.net/v/1.jpg", "width": 480, "height": 270 }
                """);
            }

            return new HttpResponseMessage(HttpStatusCode.NotFound);
        });

        var resolver = new OfficialOEmbedResolver(new HttpClient(handler));

        var vimeo = await resolver.ResolveAsync("https://vimeo.com/76979871");
        Assert.NotNull(vimeo);
        Assert.Equal("vimeo", vimeo!.Provider);
        Assert.Equal("The New Vimeo Player", vimeo.Title);

        var dm = await resolver.ResolveAsync("https://www.dailymotion.com/video/x84sh87");
        Assert.NotNull(dm);
        Assert.Equal("dailymotion", dm!.Provider);
        Assert.Equal("DM Sample", dm.Title);

        Assert.Null(await resolver.ResolveAsync("https://unsupported.example/x"));
        Assert.Null(await resolver.ResolveAsync("https://www.youtube.com/watch?v=missing"));
    }

    [Fact]
    public void SecondPassAudit_UpdatedCanonicalCoverageMatchesExpectedCounts()
    {
        var cov = CanonicalInventoryLoader.GetCoverage();
        Assert.Equal(420, cov.TotalUniqueEntries);
        Assert.Equal(39, cov.StatusCounts["MIGRATED_AND_TESTED"]);
        Assert.Equal(257, cov.StatusCounts["BLOCKED_LEGAL"]);
        Assert.Equal(49, cov.StatusCounts["DUPLICATE_ALIAS"]);
        Assert.Equal(21, cov.StatusCounts["OBSOLETE"]);
        Assert.Equal(3, cov.StatusCounts["PARTIALLY_MIGRATED"]);
        Assert.Equal(21, cov.StatusCounts["NEEDS_AUTHENTICATION"]);
        Assert.Equal(7, cov.StatusCounts["NEEDS_USER_CONFIGURATION"]);
        Assert.Equal(4, cov.StatusCounts["UNAVAILABLE_EXTERNAL_SERVICE"]);
        Assert.Equal(19, cov.StatusCounts["BLOCKED_TECHNICAL"]);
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
