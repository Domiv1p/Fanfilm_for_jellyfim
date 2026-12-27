using FanFilm.Catalog;
using FanFilm.Configuration;
using FanFilm.Core.Services;
using FanFilm.Metadata;
using FanFilm.Playback;
using FanFilm.Providers;
using FanFilm.Search;
using MediaBrowser.Controller;
using MediaBrowser.Controller.Plugins;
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

        serviceCollection.AddSingleton<ProviderRegistry>(sp => new ProviderRegistry(
        [
            sp.GetRequiredService<InternetArchiveProvider>(),
            sp.GetRequiredService<LocalLibrarySourceProvider>(),
            sp.GetRequiredService<CustomFeedSourceProvider>(),
            sp.GetRequiredService<OpenMediaCatalogProvider>()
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
    }
}
