# Feature Parity Matrix — FanFilm for Jellyfin (`v2.0.0.0`)

Central registry of original FanFilm (`plugin.video.fanfilm-2023.13.01.0` + `script.module.ptw-2023.13.01.0` + `mrknow/filmkodi` `2017.04.05.1`) features mapped to Jellyfin targets.

| ID | Feature | Original Source | Target Class / Endpoint / UI | Status | Evidence / Notes |
|---|---|---|---|---|---|
| FF-01 | Movie search (title, alt/original, Polish diacritics, year) | `indexers/movies.py` | `SearchService`, `GET /FanFilm/Search` | TESTED | `CoreTests`, `PipelineIntegrationTests`, keyless Internet Archive search |
| FF-02 | TV series search | `indexers/tvshows.py` | `SearchService`, `TvMazeClient` | TESTED | Live `api.tvmaze.com` verified + integration test |
| FF-03 | Movie catalogs (trending, popular, top rated, now playing, upcoming) | `movies.py` | `CatalogService`, `GET /FanFilm/Catalog/{id}` | PARTIALLY_IMPLEMENTED | Requires user TMDb/Trakt key; returns honest `missing-api-key` state |
| FF-04 | Public-domain movie discovery & MP4 streams (keyless real catalog) | New legal replacement | `InternetArchiveProvider` | TESTED | Live `archive.org` (22,490+ films) + unit test |
| FF-05 | Demo catalog separation | `OpenMediaCatalogProvider` | `EnableDemoCatalog` (`IsDemo=true`, default `false`) | TESTED | Verified in `PipelineIntegrationTests` & Docker `/FanFilm/Status` |
| FF-06 | TV series airing-today schedule | `tvshows.py`, `episodes.py` | `TvMazeClient.GetScheduleAsync`, `CatalogService` | TESTED | Keyless TVMaze schedule endpoint wired |
| FF-07 | Movie details & metadata | `movies.py`, `TmdbClient` | `GET /FanFilm/Details/Movie/{id}` | TESTED | Real TMDb & Internet Archive metadata |
| FF-08 | TV series details, cast, seasons, episodes (incl. specials `S00`) | `episodes.py` | `TvMazeClient`, `TmdbClient`, `GET /FanFilm/Series/{id}/Seasons` | TESTED | Live TVMaze seasons schema + `PipelineIntegrationTests` |
| FF-09 | Search history (per user) | `ptw/libraries/search.py` | `UserStateService`, `GET/DELETE /FanFilm/Search/History` | TESTED | `UserStateService_IsolatesUsersAndSanitizesPathTraversal` |
| FF-10 | Favorites / bookmarks (per user) | `bookmarks.py`, `favourites.py` | `UserStateService`, `GET/POST/DELETE /FanFilm/Favorites` | TESTED | Isolated per user ID with path-traversal protection |
| FF-11 | Local library provider + sidecar `.srt`/`.vtt` subtitles | `library.py`, `pobrane.py` | `LocalLibrarySourceProvider` | TESTED | `LocalLibrarySourceProvider_DetectsSidecarSubtitles` |
| FF-12 | Custom authorized JSON/M3U feed (SSRF hardened) | `external.py` (concept) | `CustomFeedSourceProvider`, `UrlSecurityValidator` | TESTED | 11 SSRF vectors + redirect + size-limit tests passed |
| FF-13 | Provider health checks | `checker.py` (concept) | `IProviderHealthCheck`, `GET /FanFilm/Providers/Health` | TESTED | Implemented on all 4 registered providers |
| FF-14 | Source aggregation, scoring, timeout/error isolation | `ptw/libraries/sources.py` | `SourceAggregator`, `GET /FanFilm/Sources` | TESTED | `SourceAggregator_IsolatesFaultyAndTimedOutProviders` |
| FF-15 | Playback resolution & HTTP Range stream relay | `player.py` | `PlaybackService`, `GET /FanFilm/Stream/{sourceId}` | IMPLEMENTED_NOT_TESTED | Range processing enabled for local files; SSRF-checked redirect for HTTP(S); not visually played in browser |
| FF-16 | Jellyfin `.strm` + `.nfo` export (Movies, Shows, Specials, Episodes) | `libtools.py` | `LibraryExportService`, `POST /FanFilm/Library/ExportEpisode` | TESTED | `LibraryExportService_ExportsTvShowSeasonSpecialsAndEpisodeNfo` |
| FF-17 | Jellyfin native metadata & image providers | `movies.py`, `tvshows.py` | `FanFilmMovieMetadataProvider`, `FanFilmSeriesMetadataProvider`, `FanFilmImageProvider` | IMPLEMENTED | Registered in `PluginServiceRegistrator`; DI proven by `PluginServiceRegistratorTests` |
| FF-18 | Scheduled cache cleanup task | `service.py` | `CacheCleanupTask` | IMPLEMENTED | Registered as `IScheduledTask`; DI proven by `PluginServiceRegistratorTests` |
| FF-19 | Admin config page (secrets masked, diagnostics, health) | `settings.xml` | `configPage.html` v2, `GET /FanFilm/Diagnostics` | TESTED | `/FanFilm/Diagnostics` returns HTTP 401 unauthenticated in Docker |
| FF-20 | User Explorer UI (D-pad/TV focus, details, series→episodes, inline `<video>`) | `navigator.py` | `explorerPage.html` v2 | IMPLEMENTED_NOT_TESTED | Built & embedded; visual browser test pending |
| FF-21 | Trakt integration (trending/popular/watched/anticipated) | `trakt.py`, `trakt_api2.py` | `TraktClient` | PARTIALLY_IMPLEMENTED | Requires user Trakt Client ID |
| FF-22 | Fanart.tv artwork enrichment | `episodes.py` | Config slot | PARTIALLY_IMPLEMENTED | Optional user key; TMDb/TVMaze artwork active |
| FF-23 | 19 Polish legacy third-party scrapers | `sources/pl/*.py` | `ProviderRegistry` | BLOCKED_LEGAL | Unauthorized scraping / paywalls / anti-bot gates |
| FF-24 | 31 English legacy third-party scrapers | `sources/en/*.py` | `ProviderRegistry` | BLOCKED_LEGAL | Unauthorized scraping / dead domains / anti-bot gates |
| FF-25 | Cloudflare / JS unpack / CAPTCHA bypass modules | `cloudflare.py`, `cfscrape/`, `jsunpack.py` | Excluded | BLOCKED_LEGAL | Security & access-control policy |
| FF-26 | JustWatch GraphQL private API | `indexers/justwatch/`, `jwgraph/` | Excluded | UNAVAILABLE_EXTERNAL_SERVICE | Undocumented private GraphQL schema |
| FF-27 | IMDb HTML scraping | `movies.py` | Excluded | BLOCKED_LEGAL | ToS-restricted HTML scraping |
| FF-28 | Kodi `xbmcgui` skin views & dialogs | `views.py`, `gui_utils.py` | Replaced by Jellyfin Web / native `.strm` | NOT_APPLICABLE | No Kodi API in Jellyfin |
| FF-29 | Android / Android TV native client test | Target clients | `docs/ANDROID_TV_COMPATIBILITY.md` | BLOCKED_TECHNICAL | No Android emulator/device in headless VM |
