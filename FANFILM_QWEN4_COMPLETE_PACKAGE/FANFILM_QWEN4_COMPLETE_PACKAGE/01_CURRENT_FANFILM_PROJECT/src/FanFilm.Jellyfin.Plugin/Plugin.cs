using System.Globalization;
using FanFilm.Jellyfin.Plugin.Configuration;
using MediaBrowser.Common.Configuration;
using MediaBrowser.Common.Plugins;
using MediaBrowser.Model.Plugins;
using MediaBrowser.Model.Serialization;

namespace FanFilm.Jellyfin.Plugin;

/// <summary>
/// Main entry point for the native FanFilm for Jellyfin plugin (no Kodi dependency).
/// </summary>
public sealed class Plugin : BasePlugin<PluginConfiguration>, IHasWebPages
{
    public const string PluginGuid = "a4f7c912-8b3d-4e56-9a10-7c2e5f8d3b41";

    public Plugin(IApplicationPaths applicationPaths, IXmlSerializer xmlSerializer)
        : base(applicationPaths, xmlSerializer)
    {
        Instance = this;
    }

    public static Plugin? Instance { get; private set; }

    public override string Name => "FanFilm for Jellyfin";

    public override Guid Id => Guid.Parse(PluginGuid);

    public override string Description =>
        "Independent Jellyfin recreation of FanFilm: movie/TV discovery catalogs, unified search, metadata providers, modular authorized source providers, playback resolution, and .strm library export without Kodi.";

    public IEnumerable<PluginPageInfo> GetPages() =>
    [
        new PluginPageInfo
        {
            Name = "fanfilm-config",
            EmbeddedResourcePath = string.Format(
                CultureInfo.InvariantCulture,
                "{0}.Configuration.configPage.html",
                GetType().Namespace)
        },
        new PluginPageInfo
        {
            Name = "fanfilm-explorer",
            DisplayName = "FanFilm Explorer",
            EnableInMainMenu = true,
            EmbeddedResourcePath = string.Format(
                CultureInfo.InvariantCulture,
                "{0}.Configuration.explorerPage.html",
                GetType().Namespace)
        }
    ];
}
