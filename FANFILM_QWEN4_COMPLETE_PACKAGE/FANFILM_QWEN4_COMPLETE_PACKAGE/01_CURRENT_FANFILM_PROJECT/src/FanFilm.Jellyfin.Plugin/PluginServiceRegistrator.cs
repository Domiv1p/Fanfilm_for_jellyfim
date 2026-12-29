using FanFilm.Catalog;
using FanFilm.Configuration;
using FanFilm.Core.Models;
using FanFilm.Core.Services;
using FanFilm.Jellyfin.Plugin.Providers;
using FanFilm.Jellyfin.Plugin.Tasks;
using FanFilm.Metadata;
using FanFilm.Playback;
using FanFilm.Providers;
using FanFilm.Providers.Resolvers;
using FanFilm.Providers.Scrapers;
using FanFilm.Search;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Entities;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Plugins;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Providers;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace FanFilm.Jellyfin.Plugin;

/// <summary>
/// Registers all modular FanFilm v2.0 services into Jellyfin's dependency injection container.
/// </summary>
public sealed class PluginServiceRegistrator : IPluginServiceRegistrator
{
    public void RegisterServices(IServiceCollection serviceCollection, IServerApplicationHost applicationHost)
    {
        serviceCollection.AddSingleton<Func<FanFilmSettings>>(_ =>
            () => Plugin.Instance?.Configuration.ToSettings() ?? new FanFilmSettings());

        serviceCollection.AddSingleton<CacheService>();
        serviceCollection.AddSingleton<UserStateService>(_ =>
        {
            var dataDir = Plugin.Instance?.DataFolderPath ?? Path.Combine(AppContext.BaseDirectory, "user-state");
            return new UserStateService(dataDir);
        });

        serviceCollection.AddSingleton(_ => HttpRetryHelper.CreateSafeHttpClient(TimeSpan.FromSeconds(15), allowAutoRedirect: false));
        serviceCollection.AddSingleton<TmdbClient>();
        serviceCollection.AddSingleton<TvMazeClient>();
        serviceCollection.AddSingleton<TraktClient>();
        serviceCollection.AddSingleton<AniListClient>();
        serviceCollection.AddSingleton<TheXemClient>();
        serviceCollection.AddSingleton<SubtitlesService>();
        serviceCollection.AddSingleton<OfficialOEmbedResolver>();
        serviceCollection.AddSingleton<ConnectionTestService>();
        serviceCollection.AddSingleton<MetadataService>();

        serviceCollection.AddSingleton<InternetArchiveProvider>();
        serviceCollection.AddSingleton<LocalLibrarySourceProvider>();
        serviceCollection.AddSingleton<CustomFeedSourceProvider>();
        serviceCollection.AddSingleton<OpenMediaCatalogProvider>();

        // --- Ported legacy FanFilm scrapers (resources/lib/sources/pl + /en) ---
        // Each is a real ISourceProvider: DI, settings-driven enable/disable,
        // per-provider health checks, SSRF-guarded HTTP and error isolation.
        serviceCollection.AddSingleton<AnimeZoneProvider>();
        serviceCollection.AddSingleton<NoPremiumProvider>();
        serviceCollection.AddSingleton<RapideoProvider>();
        serviceCollection.AddSingleton<TwojLimitProvider>();

        serviceCollection.AddSingleton<ResolverEngine>();

        serviceCollection.AddSingleton<ProviderRegistry>(sp => new ProviderRegistry(
        [
            sp.GetRequiredService<InternetArchiveProvider>(),
            sp.GetRequiredService<LocalLibrarySourceProvider>(),
            sp.GetRequiredService<CustomFeedSourceProvider>(),
            sp.GetRequiredService<OpenMediaCatalogProvider>(),
            sp.GetRequiredService<AnimeZoneProvider>(),
            sp.GetRequiredService<NoPremiumProvider>(),
            sp.GetRequiredService<RapideoProvider>(),
            sp.GetRequiredService<TwojLimitProvider>()
        ]));
        serviceCollection.AddSingleton<SourceAggregator>();

        serviceCollection.AddSingleton<SearchService>(sp =>
        {
            var ia = sp.GetRequiredService<InternetArchiveProvider>();
            return new SearchService(
                sp.GetRequiredService<MetadataService>(),
                sp.GetRequiredService<UserStateService>(),
                (q, p) => ia.IsEnabled() ? ia.BrowseMoviesAsync(q, p, 20) : Task.FromResult(new Core.Models.CatalogPage { Source = "internet-archive" }));
        });

        serviceCollection.AddSingleton<CatalogService>(sp =>
        {
            var ia = sp.GetRequiredService<InternetArchiveProvider>();
            var getSettings = sp.GetRequiredService<Func<FanFilmSettings>>();
            return new CatalogService(
                sp.GetRequiredService<MetadataService>(),
                () => OpenMediaCatalogProvider.Catalog.Select(c => c.Item).ToList(),
                (q, p) => ia.IsEnabled() ? ia.BrowseMoviesAsync(q, p, 20) : Task.FromResult(new Core.Models.CatalogPage { Source = "internet-archive", StatusMessage = "Internet Archive provider is disabled." }),
                () => getSettings().EnableDemoCatalog);
        });

        serviceCollection.AddSingleton<PlaybackService>();
        serviceCollection.AddSingleton<LibraryExportService>();

        // --- Jellyfin native integration (FF-17 / FF-18) ---
        // Remote metadata + image providers and the cache-cleanup scheduled task.
        // Registered against their Jellyfin interfaces so Jellyfin's provider and
        // task pipelines discover them; all logic is delegated to MetadataService
        // and CacheService (no duplicated scraping logic).
        serviceCollection.AddSingleton<IRemoteMetadataProvider<Movie, MovieInfo>, FanFilmMovieMetadataProvider>();
        serviceCollection.AddSingleton<IRemoteMetadataProvider<Series, SeriesInfo>, FanFilmSeriesMetadataProvider>();
        serviceCollection.AddSingleton<IRemoteImageProvider, FanFilmImageProvider>();
        serviceCollection.AddSingleton<CacheCleanupTask>();
        serviceCollection.AddSingleton<IScheduledTask>(sp => sp.GetRequiredService<CacheCleanupTask>());
    }
}
