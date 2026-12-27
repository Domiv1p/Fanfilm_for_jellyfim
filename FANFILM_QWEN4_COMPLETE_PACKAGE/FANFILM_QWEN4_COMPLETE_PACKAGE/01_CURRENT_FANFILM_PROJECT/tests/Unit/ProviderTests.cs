using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using FanFilm.Providers;
using Xunit;

namespace FanFilm.Tests.Unit;

public sealed class ProviderTests
{
    [Fact]
    public void ProviderRegistry_IncludesActiveAndAll50LegacyAuditedProviders()
    {
        var settings = () => new FanFilmSettings();
        var reg = new ProviderRegistry(
        [
            new OpenMediaCatalogProvider(settings),
            new LocalLibrarySourceProvider(settings)
        ]);

        var all = reg.GetAllDescriptors(includeLegacy: true);
        Assert.Equal(2, reg.GetActiveProviders().Count);
        Assert.Equal(52, all.Count);
        Assert.Equal(19, all.Count(p => p.Category == "legacy-pl"));
        Assert.Equal(31, all.Count(p => p.Category == "legacy-en"));
    }

    [Fact]
    public async Task OpenMediaCatalogProvider_FindsAndResolvesBigBuckBunny()
    {
        var provider = new OpenMediaCatalogProvider(() => new FanFilmSettings { EnableOpenMediaProvider = true });
        var sources = await provider.SearchAsync(new SourceSearchRequest("Big Buck Bunny", MediaType.Movie, 2008));

        Assert.Single(sources);
        var resolved = await provider.ResolveAsync(sources[0]);
        Assert.NotNull(resolved);
        Assert.True(resolved!.SupportsDirectPlay);
        Assert.EndsWith(".mp4", resolved.ResolvedUrl, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task LocalLibrarySourceProvider_MatchesMoviesAndEpisodes()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"fanfilm-local-{Guid.NewGuid():N}");
        try
        {
            Directory.CreateDirectory(dir);
            var moviePath = Path.Combine(dir, "Sintel (2010) 1080p.mp4");
            var epPath = Path.Combine(dir, "Dark S01E03 720p.mkv");
            await File.WriteAllTextAsync(moviePath, "fake-mp4");
            await File.WriteAllTextAsync(epPath, "fake-mkv");

            var provider = new LocalLibrarySourceProvider(() => new FanFilmSettings
            {
                EnableLocalLibraryProvider = true,
                LocalLibraryPaths = [dir]
            });

            var mv = await provider.SearchAsync(new SourceSearchRequest("Sintel", MediaType.Movie, 2010));
            Assert.Single(mv);
            Assert.Equal(SourceQuality.FullHD1080, mv[0].Quality);

            var ep = await provider.SearchAsync(new SourceSearchRequest("Dark", MediaType.Episode, Season: 1, Episode: 3));
            Assert.Single(ep);
            Assert.Equal(SourceQuality.HD720, ep[0].Quality);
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
    public async Task SourceAggregator_IsolatesFaultyAndTimedOutProviders()
    {
        var good = new OpenMediaCatalogProvider(() => new FanFilmSettings { EnableOpenMediaProvider = true });
        var failing = new FaultyProvider("fail-1", throwTimeout: false);
        var slow = new FaultyProvider("slow-1", throwTimeout: true);

        var reg = new ProviderRegistry([good, failing, slow]);
        var agg = new SourceAggregator(reg, new CacheService(), () => new FanFilmSettings
        {
            EnableOpenMediaProvider = true,
            ProviderTimeoutSeconds = 1,
            MinimumQuality = 480
        });

        var result = await agg.FindSourcesAsync(new SourceSearchRequest("Sintel", MediaType.Movie));
        Assert.Single(result.Sources);
        Assert.Equal(2, result.Errors.Count);
        Assert.Contains(result.Errors, e => e.TimedOut);
    }

    private sealed class FaultyProvider(string id, bool throwTimeout) : ISourceProvider
    {
        public ProviderDescriptor Descriptor { get; } = new()
        {
            Id = id,
            Name = id,
            IsActiveImplementation = true,
            SupportsMovies = true,
            SupportsSeries = true,
            MigrationStatus = ProviderMigrationStatus.FullyImplemented
        };

        public bool IsEnabled() => true;

        public async Task<IReadOnlyList<SourceResult>> SearchAsync(SourceSearchRequest request, CancellationToken ct = default)
        {
            if (throwTimeout)
            {
                await Task.Delay(TimeSpan.FromSeconds(10), ct);
                return [];
            }

            throw new InvalidOperationException("Simulated provider error");
        }

        public Task<PlaybackResolution?> ResolveAsync(SourceResult source, CancellationToken ct = default) =>
            Task.FromResult<PlaybackResolution?>(null);
    }
}
