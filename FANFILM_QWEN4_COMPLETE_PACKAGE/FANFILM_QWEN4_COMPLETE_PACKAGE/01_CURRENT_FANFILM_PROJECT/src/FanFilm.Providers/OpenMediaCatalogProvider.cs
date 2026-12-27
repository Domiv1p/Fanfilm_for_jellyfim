using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;

namespace FanFilm.Providers;

/// <summary>
/// Legitimate Creative Commons / Open Media catalog (Blender Foundation open movies).
/// Enables zero-credential catalog browsing, source selection, and playback validation.
/// </summary>
public sealed class OpenMediaCatalogProvider : ISourceProvider, IProviderHealthCheck
{
    private readonly Func<FanFilmSettings> _settingsAccessor;

    public static IReadOnlyList<(MediaItem Item, SourceResult Source)> Catalog { get; } =
    [
        (
            new MediaItem
            {
                Id = "openmedia:big-buck-bunny",
                MediaType = MediaType.Movie,
                Title = "Big Buck Bunny",
                OriginalTitle = "Big Buck Bunny",
                Year = 2008,
                RuntimeMinutes = 10,
                Rating = 6.5,
                OriginalLanguage = "en",
                Genres = ["Animation", "Comedy", "Short"],
                Overview = "[DEMO] A large and lovable rabbit deals with three tiny bullies, led by a flying squirrel, in this Creative Commons open movie by the Blender Foundation.",
                PosterUrl = "https://peach.blender.org/wp-content/uploads/title_anouncement.jpg",
                BackdropUrl = "https://peach.blender.org/wp-content/uploads/bbb-splash.png",
                IsDemo = true,
                SourceCatalog = "demo-open-media"
            },
            new SourceResult
            {
                Id = "openmedia-src-bbb-1080",
                ProviderId = "open-media",
                ProviderName = "Open Media Demo Catalog (CC)",
                Title = "[DEMO] Big Buck Bunny (1080p MP4 - Blender CC-BY)",
                Url = "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/BigBuckBunny.mp4",
                StreamType = "direct",
                Quality = SourceQuality.FullHD1080,
                QualityLabel = "1080p",
                Language = "en",
                AudioLabel = "EN Original",
                Container = "mp4",
                IsDirectPlayable = true,
                RequiresAuth = false,
                IsDemo = true
            }
        ),
        (
            new MediaItem
            {
                Id = "openmedia:sintel",
                MediaType = MediaType.Movie,
                Title = "Sintel",
                OriginalTitle = "Sintel",
                Year = 2010,
                RuntimeMinutes = 15,
                Rating = 7.4,
                OriginalLanguage = "en",
                Genres = ["Animation", "Fantasy", "Adventure", "Short"],
                Overview = "[DEMO] A lonely young woman searches for a baby dragon she befriended in this open movie produced by the Blender Institute.",
                PosterUrl = "https://durian.blender.org/wp-content/uploads/2010/06/05.8b_comp_000272.jpg",
                BackdropUrl = "https://durian.blender.org/wp-content/uploads/2010/06/05.8b_comp_000272.jpg",
                IsDemo = true,
                SourceCatalog = "demo-open-media"
            },
            new SourceResult
            {
                Id = "openmedia-src-sintel-1080",
                ProviderId = "open-media",
                ProviderName = "Open Media Demo Catalog (CC)",
                Title = "[DEMO] Sintel (1080p MP4 - Blender CC-BY)",
                Url = "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/Sintel.mp4",
                StreamType = "direct",
                Quality = SourceQuality.FullHD1080,
                QualityLabel = "1080p",
                Language = "en",
                AudioLabel = "EN Original",
                Container = "mp4",
                IsDirectPlayable = true,
                RequiresAuth = false,
                IsDemo = true
            }
        ),
        (
            new MediaItem
            {
                Id = "openmedia:tears-of-steel",
                MediaType = MediaType.Movie,
                Title = "Tears of Steel",
                OriginalTitle = "Tears of Steel",
                Year = 2012,
                RuntimeMinutes = 12,
                Rating = 6.8,
                OriginalLanguage = "en",
                Genres = ["Sci-Fi", "Action", "Short"],
                Overview = "[DEMO] In a dystopian future Amsterdam, a group of warriors and scientists attempt to save the world from destructive robots.",
                IsDemo = true,
                SourceCatalog = "demo-open-media"
            },
            new SourceResult
            {
                Id = "openmedia-src-tos-1080",
                ProviderId = "open-media",
                ProviderName = "Open Media Demo Catalog (CC)",
                Title = "[DEMO] Tears of Steel (1080p MP4 - Blender CC-BY)",
                Url = "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/TearsOfSteel.mp4",
                StreamType = "direct",
                Quality = SourceQuality.FullHD1080,
                QualityLabel = "1080p",
                Language = "en",
                AudioLabel = "EN Original",
                Container = "mp4",
                IsDirectPlayable = true,
                RequiresAuth = false,
                IsDemo = true
            }
        ),
        (
            new MediaItem
            {
                Id = "openmedia:elephants-dream",
                MediaType = MediaType.Movie,
                Title = "Elephants Dream",
                OriginalTitle = "Elephants Dream",
                Year = 2006,
                RuntimeMinutes = 11,
                Rating = 6.0,
                OriginalLanguage = "en",
                Genres = ["Animation", "Sci-Fi", "Short"],
                Overview = "[DEMO] The world's first open movie follows two characters exploring a surreal, ever-changing mechanical universe.",
                IsDemo = true,
                SourceCatalog = "demo-open-media"
            },
            new SourceResult
            {
                Id = "openmedia-src-ed-720",
                ProviderId = "open-media",
                ProviderName = "Open Media Demo Catalog (CC)",
                Title = "[DEMO] Elephants Dream (720p MP4 - Blender CC-BY)",
                Url = "https://commondatastorage.googleapis.com/gtv-videos-bucket/sample/ElephantsDream.mp4",
                StreamType = "direct",
                Quality = SourceQuality.HD720,
                QualityLabel = "720p",
                Language = "en",
                AudioLabel = "EN Original",
                Container = "mp4",
                IsDirectPlayable = true,
                RequiresAuth = false,
                IsDemo = true
            }
        )
    ];

    public OpenMediaCatalogProvider(Func<FanFilmSettings> settingsAccessor)
    {
        _settingsAccessor = settingsAccessor;
    }

    public ProviderDescriptor Descriptor { get; } = new()
    {
        Id = "open-media",
        Name = "Open Media Demo Catalog (CC)",
        Language = "en",
        Category = "demo",
        EnabledByDefault = false,
        IsActiveImplementation = true,
        IsDemo = true,
        SupportsMovies = true,
        SupportsSeries = false,
        RequiresAuth = false,
        MigrationStatus = ProviderMigrationStatus.FullyImplemented,
        Notes = "Optional DEMO catalog (disabled by default in production) with 4 Blender Foundation CC movies for playback verification."
    };

    public bool IsEnabled() => _settingsAccessor().EnableDemoCatalog;

    public Task<ProviderHealthReport> CheckHealthAsync(CancellationToken ct = default) =>
        Task.FromResult(new ProviderHealthReport(
            Descriptor.Id,
            Descriptor.Name,
            IsEnabled(),
            IsEnabled(),
            IsEnabled() ? "healthy-demo" : "disabled",
            IsEnabled() ? "Demo catalog enabled (4 CC test films)." : "Demo catalog is disabled (EnableDemoCatalog=false).",
            0,
            DateTimeOffset.UtcNow));

    public Task<IReadOnlyList<SourceResult>> SearchAsync(SourceSearchRequest request, CancellationToken ct = default)
    {
        if (request.MediaType != MediaType.Movie)
        {
            return Task.FromResult<IReadOnlyList<SourceResult>>([]);
        }

        var queryNorm = TitleNormalizer.NormalizeForMatch(request.Title);
        var matches = Catalog
            .Where(entry =>
                TitleNormalizer.TitlesMatch(request.Title, entry.Item.Title) ||
                (!string.IsNullOrEmpty(queryNorm) && TitleNormalizer.NormalizeForMatch(entry.Item.Title).Contains(queryNorm, StringComparison.Ordinal)))
            .Select(entry => entry.Source)
            .ToList();

        return Task.FromResult<IReadOnlyList<SourceResult>>(matches);
    }

    public Task<PlaybackResolution?> ResolveAsync(SourceResult source, CancellationToken ct = default)
    {
        return Task.FromResult<PlaybackResolution?>(new PlaybackResolution
        {
            SourceId = source.Id,
            ProviderId = Descriptor.Id,
            ResolvedUrl = source.Url,
            StreamType = source.StreamType,
            Container = source.Container ?? "mp4",
            MimeType = "video/mp4",
            SupportsDirectPlay = true,
            SupportsDirectStream = true,
            Subtitles = source.Subtitles
        });
    }
}
