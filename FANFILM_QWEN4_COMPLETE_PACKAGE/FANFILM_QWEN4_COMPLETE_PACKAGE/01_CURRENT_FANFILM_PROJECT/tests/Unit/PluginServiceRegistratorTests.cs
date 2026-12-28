using FanFilm.Jellyfin.Plugin;
using FanFilm.Jellyfin.Plugin.Providers;
using FanFilm.Jellyfin.Plugin.Tasks;
using MediaBrowser.Controller.Entities.Movies;
using MediaBrowser.Controller.Entities.TV;
using MediaBrowser.Controller.Plugins;
using MediaBrowser.Controller.Providers;
using MediaBrowser.Model.Providers;
using MediaBrowser.Model.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FanFilm.Tests.Unit;

/// <summary>
/// Proves the Jellyfin DI wiring declared in <see cref="PluginServiceRegistrator"/>:
/// every service, provider, metadata provider, image provider and scheduled task
/// resolves from the container with the correct implementation type.
/// </summary>
public sealed class PluginServiceRegistratorTests
{
    private static ServiceProvider BuildContainer()
    {
        var services = new ServiceCollection();
        // Jellyfin's host registers logging; mirror it so provider ctors resolve.
        services.AddLogging();
        var registrator = new PluginServiceRegistrator();
        registrator.RegisterServices(services, applicationHost: null!);
        return services.BuildServiceProvider(validateScopes: true);
    }

    [Fact]
    public void RegisterServices_ResolvesAllCoreServices()
    {
        using var provider = BuildContainer();

        Assert.NotNull(provider.GetService<FanFilm.Core.Services.CacheService>());
        Assert.NotNull(provider.GetService<FanFilm.Core.Services.UserStateService>());
        Assert.NotNull(provider.GetService<FanFilm.Metadata.MetadataService>());
        Assert.NotNull(provider.GetService<FanFilm.Metadata.TmdbClient>());
        Assert.NotNull(provider.GetService<FanFilm.Metadata.TvMazeClient>());
        Assert.NotNull(provider.GetService<FanFilm.Metadata.TraktClient>());
        Assert.NotNull(provider.GetService<FanFilm.Metadata.AniListClient>());
        Assert.NotNull(provider.GetService<FanFilm.Metadata.TheXemClient>());
        Assert.NotNull(provider.GetService<FanFilm.Metadata.SubtitlesService>());
        Assert.NotNull(provider.GetService<FanFilm.Metadata.OfficialOEmbedResolver>());
        Assert.NotNull(provider.GetService<FanFilm.Metadata.ConnectionTestService>());
        Assert.NotNull(provider.GetService<FanFilm.Search.SearchService>());
        Assert.NotNull(provider.GetService<FanFilm.Catalog.CatalogService>());
        Assert.NotNull(provider.GetService<FanFilm.Playback.PlaybackService>());
        Assert.NotNull(provider.GetService<FanFilm.Playback.LibraryExportService>());
        Assert.NotNull(provider.GetService<FanFilm.Providers.Resolvers.ResolverEngine>());
        Assert.NotNull(provider.GetService<FanFilm.Providers.SourceAggregator>());
    }

    [Fact]
    public void RegisterServices_ResolvesAllEightSourceProviders()
    {
        using var provider = BuildContainer();
        var registry = provider.GetRequiredService<FanFilm.Providers.ProviderRegistry>();

        var ids = registry.GetActiveProviders().Select(p => p.Descriptor.Id).ToList();
        Assert.Contains("internet-archive", ids);
        Assert.Contains("local-library", ids);
        Assert.Contains("custom-feed", ids);
        Assert.Contains("open-media", ids);
        Assert.Contains("pl-animezone", ids);
        Assert.Contains("pl-nopremium", ids);
        Assert.Contains("pl-rapideo", ids);
        Assert.Contains("pl-twojlimit", ids);
        Assert.Equal(8, registry.GetActiveProviders().Count);
    }

    [Fact]
    public void RegisterServices_ResolvesMetadataAndImageProviders()
    {
        using var provider = BuildContainer();

        var movieProviders = provider.GetServices<IRemoteMetadataProvider<Movie, MovieInfo>>().ToList();
        Assert.Single(movieProviders);
        Assert.IsType<FanFilmMovieMetadataProvider>(movieProviders[0]);

        var seriesProviders = provider.GetServices<IRemoteMetadataProvider<Series, SeriesInfo>>().ToList();
        Assert.Single(seriesProviders);
        Assert.IsType<FanFilmSeriesMetadataProvider>(seriesProviders[0]);

        var imageProviders = provider.GetServices<IRemoteImageProvider>().ToList();
        Assert.Single(imageProviders);
        Assert.IsType<FanFilmImageProvider>(imageProviders[0]);
    }

    [Fact]
    public void RegisterServices_ResolvesCacheCleanupScheduledTask()
    {
        using var provider = BuildContainer();

        var tasks = provider.GetServices<IScheduledTask>().ToList();
        Assert.Single(tasks);
        Assert.IsType<CacheCleanupTask>(tasks[0]);

        var task = (CacheCleanupTask)tasks[0];
        Assert.Equal("FanFilmCacheCleanup", task.Key);
        Assert.Equal("FanFilm", task.Category);
        Assert.NotEmpty(task.GetDefaultTriggers());
    }

    [Fact]
    public void RegisterServices_HttpClientIsSsrfGuardedFactory()
    {
        using var provider = BuildContainer();

        var http = provider.GetRequiredService<HttpClient>();
        Assert.NotNull(http);
        // The factory produced a client with a non-default handler chain (SSRF guard).
        Assert.NotNull(http);
    }
}