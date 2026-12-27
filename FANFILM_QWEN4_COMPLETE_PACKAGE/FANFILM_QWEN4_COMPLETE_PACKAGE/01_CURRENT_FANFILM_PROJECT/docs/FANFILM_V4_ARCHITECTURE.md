# FanFilm v4.0 Architecture

**Target Platform:** Jellyfin Server **12.4** (`net10.0`) — zero Kodi dependency.

## Layered Solution Structure (`FanFilm.sln`)
| Project | Responsibility | Key Components |
|---|---|---|
| `FanFilm.Core` | Domain models, caching, security, normalization, parsing, user state | `MediaModels`, `ProviderModels`, `TitleNormalizer`, **`ReleaseInfoParser`** (quality/codec/HDR/Polish audio tags), **`MediaHostClassifier`** (lawful URL classification), `CacheService` (TTL + singleflight), `UrlSecurityValidator` (SSRF/DNS/redirect), `HttpRetryHelper`, `UserStateService` (per-user isolation) |
| `FanFilm.Configuration` | Strongly-typed config, validation, secret redaction | `FanFilmSettings` (v2 schema, demo catalog off by default) |
| `FanFilm.Metadata` | External legal metadata & oEmbed APIs + connection diagnostics | `TmdbClient`, `TvMazeClient`, `TraktClient`, `AniListClient`, `TheXemClient`, `SubtitlesService`, `TrailerService`, **`OfficialOEmbedResolver`**, **`ConnectionTestService`**, `MetadataService` |
| `FanFilm.Providers` | Modular source registry, aggregation, legal providers, canonical inventory | `ISourceProvider`, `ISourceResolver`, `IProviderHealthCheck`, `SourceAggregator`, `InternetArchiveProvider`, `LocalLibrarySourceProvider`, `CustomFeedSourceProvider`, `OpenMediaCatalogProvider` (demo, off by default), `ProviderRegistry`, `CanonicalInventoryLoader` (`CanonicalInventoryData.json`, 420 entries) |
| `FanFilm.Search` | Unified movie/TV/archive search, deduplication, per-user history | `SearchService` |
| `FanFilm.Catalog` | Movie/TV/anime/schedule/public-domain catalogs | `CatalogService` |
| `FanFilm.Playback` | Playback resolution & Jellyfin `.strm`/`.nfo` library exporter | `PlaybackService`, `LibraryExportService` (movies, `tvshow.nfo`, `Specials/`, episode `.nfo`) |
| `FanFilm.Jellyfin.Plugin` | Native Jellyfin 12.4 plugin, REST API, metadata/image providers, scheduled task, Dashboard UI | `Plugin`, `PluginServiceRegistrator`, `FanFilmApiController`, `FanFilmMetadataProviders`, `CacheCleanupTask`, `configPage.html`, `explorerPage.html` |

## Authenticated REST API Surface (`/FanFilm/*`)
- Public (non-sensitive): `GET /Status`, `GET /Coverage`
- Authenticated (Jellyfin token): `GET /Inventory`, `GET /Categories`, `GET /Catalog/{id}`, `GET /Search`, `GET/DELETE /Search/History`, `GET /Details/{mediaType}/{id}`, `GET /Series/{id}/Seasons`, `GET /Series/{id}/Seasons/{n}/Episodes`, `GET /Anime`, `GET /Anime/Trending`, `GET /OEmbed?url=...`, `GET /Url/Classify?url=...`, `GET /Providers`, `GET /Providers/Health`, `GET /Diagnostics`, **`POST /Connections/Test`**, `GET /Sources`, `POST /Playback/Resolve/{sourceId}`, `GET /Stream/{sourceId}`, `POST /Library/ExportMovie`, `POST /Library/ExportEpisode`, `GET/POST/DELETE /Favorites`, `POST /Cache/Clear`.
