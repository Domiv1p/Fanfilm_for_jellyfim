using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using FanFilm.Playback;
using FanFilm.Providers;
using Xunit;

namespace FanFilm.Tests.Unit;

public sealed class CoreTests
{
    [Theory]
    [InlineData("Żółć & Łódź: Część 2", "zolc and lodz czesc 2")]
    [InlineData("Big Buck Bunny (2008)", "big buck bunny 2008")]
    [InlineData("   The   Matrix   ", "the matrix")]
    public void TitleNormalizer_NormalizesUnicodeAndPunctuation(string input, string expected)
    {
        Assert.Equal(expected, TitleNormalizer.NormalizeForMatch(input));
    }

    [Theory]
    [InlineData("Breaking.Bad.S02E05.1080p.mkv", 2, 5)]
    [InlineData("Show s1 e12", 1, 12)]
    [InlineData("Movie.2024.1080p.mp4", null, null)]
    public void TitleNormalizer_ExtractsSeasonEpisode(string input, int? expectedS, int? expectedE)
    {
        var (s, e) = TitleNormalizer.ExtractSeasonEpisode(input);
        Assert.Equal(expectedS, s);
        Assert.Equal(expectedE, e);
    }

    [Fact]
    public void TitleNormalizer_ExtractsYearAndSanitizesFilename()
    {
        Assert.Equal(2023, TitleNormalizer.ExtractYear("Oppenheimer (2023) 1080p"));
        var safe = TitleNormalizer.SanitizeFileName("Movie: Part 1 / Director's Cut");
        Assert.DoesNotContain('/', safe);
    }

    [Fact]
    public async Task CacheService_SupportsTtlInvalidationAndSingleflight()
    {
        var cache = new CacheService();
        var calls = 0;

        var tasks = Enumerable.Range(0, 8).Select(_ => cache.GetOrCreateAsync(
            "sf:key",
            TimeSpan.FromMinutes(1),
            async ct =>
            {
                await Task.Delay(30, ct);
                return Interlocked.Increment(ref calls);
            }));

        var results = await Task.WhenAll(tasks);
        Assert.Equal(1, calls);
        Assert.All(results, r => Assert.Equal(1, r));

        cache.Set("prefix:a", "1", TimeSpan.FromMinutes(1));
        cache.Set("prefix:b", "2", TimeSpan.FromMinutes(1));
        cache.Set("other:c", "3", TimeSpan.FromMinutes(1));

        var removed = cache.InvalidateByPrefix("prefix:");
        Assert.Equal(2, removed);
        Assert.True(cache.TryGet<string>("other:c", out var c));
        Assert.Equal("3", c);

        cache.Set("exp:1", "v", TimeSpan.FromMilliseconds(1));
        await Task.Delay(15);
        Assert.False(cache.TryGet<string>("exp:1", out _));
    }

    [Fact]
    public void SearchHistoryAndFavoritesStores_PersistToDisk()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"fanfilm-test-{Guid.NewGuid():N}");
        try
        {
            var histPath = Path.Combine(dir, "history.json");
            var favPath = Path.Combine(dir, "favorites.json");

            var hist = new SearchHistoryStore(histPath);
            hist.Record("Big Buck Bunny", MediaType.Movie, 2008);
            hist.Record("Big Buck Bunny", MediaType.Movie, 2008);
            Assert.Single(hist.GetAll());
            Assert.Equal(2, hist.GetAll()[0].HitCount);

            var histReloaded = new SearchHistoryStore(histPath);
            Assert.Single(histReloaded.GetAll());

            var fav = new FavoritesStore(favPath);
            fav.AddOrUpdate(new MediaItem { Id = "openmedia:sintel", Title = "Sintel", MediaType = MediaType.Movie, Year = 2010 });
            Assert.Single(new FavoritesStore(favPath).GetAll(MediaType.Movie));
            Assert.Empty(new FavoritesStore(favPath).GetAll(MediaType.Series));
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
    public void Settings_ValidatesAndRedactsSecrets()
    {
        var s = new FanFilmSettings { TmdbApiKey = "super-secret-1234", ProviderTimeoutSeconds = 0 };
        var errors = s.Validate();
        Assert.NotEmpty(errors);
        Assert.Equal("****1234", FanFilmSettings.RedactSecret(s.TmdbApiKey));
        Assert.Equal("(not set)", FanFilmSettings.RedactSecret(""));
    }

    [Fact]
    public void LibraryExportService_GeneratesStrmAndNfoFiles()
    {
        var dir = Path.Combine(Path.GetTempPath(), $"fanfilm-strm-{Guid.NewGuid():N}");
        try
        {
            var exporter = new LibraryExportService(() => new FanFilmSettings { StrmExportPath = dir, AutoCreateNfoFiles = true });
            var item = new MediaItem
            {
                Title = "Big Buck Bunny",
                Year = 2008,
                Overview = "A <rabbit> & friends.",
                Genres = ["Animation"],
                ExternalIds = new ExternalIds { TmdbId = "10378" }
            };
            var res = new PlaybackResolution { ResolvedUrl = "https://example.org/bbb.mp4" };

            var export = exporter.ExportMovie(item, res);
            Assert.True(export.Success);
            Assert.True(File.Exists(export.StrmPath));
            Assert.True(File.Exists(export.NfoPath));
            Assert.Contains("https://example.org/bbb.mp4", File.ReadAllText(export.StrmPath!));
            Assert.Contains("&lt;rabbit&gt; &amp; friends.", File.ReadAllText(export.NfoPath!));
        }
        finally
        {
            if (Directory.Exists(dir))
            {
                Directory.Delete(dir, true);
            }
        }
    }
}
