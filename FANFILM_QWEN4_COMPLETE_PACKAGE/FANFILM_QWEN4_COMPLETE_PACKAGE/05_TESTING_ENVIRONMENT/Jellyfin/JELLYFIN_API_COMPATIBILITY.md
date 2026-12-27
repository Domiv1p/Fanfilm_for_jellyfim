# Jellyfin API Compatibility (`12.4` / `net10.0`)

## Verified Extension Points Used
| Jellyfin Interface / Mechanism | Package | Usage in FanFilm for Jellyfin |
|---|---|---|
| `BasePlugin<PluginConfiguration>` | `MediaBrowser.Common.Plugins` | Plugin identity (GUID, name, version, description) & XML config persistence |
| `IHasWebPages` | `MediaBrowser.Model.Plugins` | Registers `configPage.html` (Settings) and `explorerPage.html` (Catalog/Search/Playback UI) in Dashboard |
| `IPluginServiceRegistrator` | `MediaBrowser.Controller.Plugins` | Registers singleton Core, Cache, Metadata, Provider, Search, Catalog, Playback services |
| ASP.NET Core `ControllerBase` | Jellyfin Web Host | Exposes REST API under `/FanFilm/*` with OpenAPI/Swagger compatibility |
| `IRemoteMetadataProvider<Movie, MovieInfo>` | `MediaBrowser.Controller.Providers` | Supplies movie metadata & search results directly to Jellyfin's native library scanner |
| `IRemoteMetadataProvider<Series, SeriesInfo>` | `MediaBrowser.Controller.Providers` | Supplies TV series metadata & search results directly to Jellyfin's native library scanner |
| `IRemoteImageProvider` | `MediaBrowser.Controller.Providers` | Supplies poster/backdrop artwork URLs for movies and series |
| `IScheduledTask` | `MediaBrowser.Model.Tasks` | Native Dashboard Scheduled Tasks: Cache Cleanup & Library `.strm` Sync |

## Stock Frontend Limitations & Solutions
- **Limitation:** Jellyfin plugins cannot arbitrarily add new top-level tabs or custom playback source picker modals to stock Android TV, Android, or iOS clients.
- **Supported Solution:**
  1. Full interactive discovery/search/source selection runs in the plugin's Dashboard Explorer page (`IHasWebPages`) and REST API (`/FanFilm/*`).
  2. One-click **Export to Library (`.strm` + `.nfo`)** materializes authorized playable items inside a standard Jellyfin library folder, enabling 100% native UI, poster grids, details pages, and playback on **Desktop Web, Android, Android TV, and Tablets**.
