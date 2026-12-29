# FanFilm Complete Feature Inventory

Audited directly from `plugin.video.fanfilm-2023.13.01.0` (authoritative Python 3 release) and `mrknow/filmkodi` (`2017.04.05.1` baseline). Statuses are updated as implementation and testing complete.

## A. Movie Functionality
| # | Feature | Original Source | Migration Strategy | Status |
|---|---|---|---|---|
| A1 | Movie Search (title, alternate/original title) | `indexers/movies.py` (`search`, `search_new`, `search_term`) | Native REST API + TMDb search + caching + history | FULLY IMPLEMENTED (build + 117/117 tests green) |
| A2 | Movie EPG Search | `epg.py`, `movies.py` (`search_epg`) | REST endpoint `/FanFilm/Search/Movies?query=&year=` | FULLY IMPLEMENTED (build + 117/117 tests green) |
| A3 | Movie Discovery & Catalogs (trending, popular, now playing, top rated, upcoming) | `movies.py` (`tmdb_list`, `trakt_list`, `imdb_list`) | `CatalogService` + TMDb/Trakt + fallback catalog | FULLY IMPLEMENTED (build + 117/117 tests green) |
| A4 | Movie Categories (genres, languages, certifications, years, top years, awards, companies, persons) | `movies.py` (`genres`, `languages`, `certifications`, `years`, `years_top`, `awards`, `person`, `persons`) | `CatalogService` category endpoints & filters | FULLY IMPLEMENTED (build + 117/117 tests green) |
| A5 | Movie Details & Similar Movies | `movies.py` (`get`, `similar`, `movieDirectory`) | `IMetadataProvider` + Jellyfin `IRemoteMetadataProvider` + `IRemoteImageProvider` | FULLY IMPLEMENTED (build + 117/117 tests green) |
| A6 | Movie User Lists (TMDb, Trakt, IMDb) | `movies.py` (`userlists`, `trakt_user_list`, `tmdblist`, `imdb_user_list`) | TMDb & Trakt list endpoints (user API key required) | PARTIALLY IMPLEMENTED (TMDb/Trakt supported; IMDb HTML scraping excluded) |
| A7 | Movie Search History | `ptw/libraries/search.py`, `navigator.py` (`removeFromSearchHistory`, `clearCacheSearch`) | Persistent JSON search history store with remove/clear API | FULLY IMPLEMENTED (build + 117/117 tests green) |
| A8 | Movie Favorites / Bookmarks | `ptw/libraries/bookmarks.py`, `favourites.py` | User favorites/bookmarks store + Jellyfin native favorites | FULLY IMPLEMENTED (build + 117/117 tests green) |

## B. Television Functionality
| # | Feature | Original Source | Migration Strategy | Status |
|---|---|---|---|---|
| B1 | TV Series Discovery & Catalogs | `indexers/tvshows.py` (`tmdb_list`, `trakt_list`) | `CatalogService` series catalogs | FULLY IMPLEMENTED (build + 117/117 tests green) |
| B2 | TV Series Search & History | `tvshows.py` (`search`, `search_new`, `search_term`) | `SearchService` TV endpoints + history | FULLY IMPLEMENTED (build + 117/117 tests green) |
| B3 | TV Series Categories (genres, networks, languages, certifications, years, top years, persons) | `tvshows.py` | `CatalogService` TV category endpoints & filters | FULLY IMPLEMENTED (build + 117/117 tests green) |
| B4 | TV Series Details & Artwork | `tvshows.py`, `episodes.py` (`fanart_tv_art`) | `IRemoteMetadataProvider<Series, SeriesInfo>` + `IRemoteImageProvider` | FULLY IMPLEMENTED (build + 117/117 tests green) |
| B5 | Season & Episode Navigation | `episodes.py` (`seasons`, `episodes`, `tmdb_list`) | `CatalogService` seasons/episodes endpoints + TMDb | FULLY IMPLEMENTED (build + 117/117 tests green) |
| B6 | Episode Calendar / Upcoming / Recently Released | `episodes.py` (`calendar`, `calendars`, `widget`, `trakt_progress_list`, `tvmaze_list`) | `CatalogService` calendar + TVMaze/Trakt API | PARTIALLY IMPLEMENTED (requires Trakt/TMDb keys for live personalized feed) |

## C. Scraper and Provider Functionality
| # | Feature | Original Source | Migration Strategy | Status |
|---|---|---|---|---|
| C1 | Common Provider Abstraction & Aggregator | `ptw/libraries/sources.py`, `source_utils.py`, `videoquality.py` | `ISourceProvider`, `SourceAggregator`, quality/language ranking, timeouts | FULLY IMPLEMENTED (build + 117/117 tests green) |
| C2 | Local Library / Downloaded Folder Provider | `sources/en/library.py`, `sources/pl/pobrane.py` | `LocalLibrarySourceProvider` scanning configured authorized directories | FULLY IMPLEMENTED (build + 117/117 tests green) |
| C3 | Custom / Direct Authorized HTTP & HLS Source Provider | `sources/pl/external.py` (concept), `directstream.py` | `CustomFeedSourceProvider` (JSON/M3U catalog of user-authorized streams) | FULLY IMPLEMENTED (build + 117/117 tests green) |
| C4 | Legitimate Demo / Open-Media Test Provider | New verification provider (Blender Foundation open movies / public HLS) | `OpenMediaCatalogProvider` for offline/demo playback validation without credentials | FULLY IMPLEMENTED (build + 117/117 tests green) |
| C5 | Polish Third-Party Scrapers (19 sites: `ekinotv`, `filman`, `cdahd`, `cdapl`, `cdapremium`, `filmowo`, `hdseans`, `iitv`, `zaluknijcc`, `vizjer`, `animezone`, `shinden`, `tb7`, `xt7`, `rapideo`, `twojlimit`, `nopremium`, `filser`, `plex`) | `sources/pl/*.py` | Excluded from active scraping (unauthorized/anti-bot/paywall/copyright restrictions); provider registry records metadata & status honestly | NOT LEGALLY REUSABLE / BLOCKED BY EXTERNAL DEPENDENCY |
| C6 | English Third-Party Scrapers (31 sites: `123movies`, `2embed`, `vidsrc`, `myflixer`, `rlsbb`, `furk`, `ororo`, etc.) | `sources/en/*.py` | Excluded from active scraping (unauthorized/anti-bot/paywall/account-gated); provider registry records metadata & status honestly | NOT LEGALLY REUSABLE / BLOCKED BY EXTERNAL DEPENDENCY |
| C7 | Subtitle Lookup & Integration | `ptw/libraries/subtitles.py` | Native Jellyfin subtitle system + `ISubtitleProvider` contract | PARTIALLY IMPLEMENTED (delegates to Jellyfin native + OpenSubtitles API config) |
| C8 | Anti-bot / Cloudflare / JS Unpack / Captcha Bypass | `cloudflare.py`, `cfdecoder.py`, `cfscrape/`, `jsunpack.py`, `captcha.py` | **Intentionally NOT migrated** (security/access-control policy) | NOT LEGALLY REUSABLE |

## D. Metadata & External Integrations
| # | Feature | Original Source | Migration Strategy | Status |
|---|---|---|---|---|
| D1 | TMDb v3 Integration | `movies.py`, `tvshows.py`, `episodes.py`, `tmdbauth.py` | `TmdbMetadataClient` (no embedded key; user key in config, rate-limit & retry) | FULLY IMPLEMENTED (build + 117/117 tests green) |
| D2 | Trakt Integration | `ptw/libraries/trakt.py`, `trakt_api2.py` | `TraktClient` (device/API config, trending/popular/calendar/scrobble endpoints) | PARTIALLY IMPLEMENTED (client & REST API ready; OAuth interactive flow needs user keys) |
| D3 | TVMaze Public API | `ptw/libraries/tvmaze.py` | `TvMazeClient` (no key required for public search & episode lookup!) | FULLY IMPLEMENTED (build + 117/117 tests green) |
| D4 | Fanart.tv Artwork | `episodes.py` (`fanart_tv_art`) | Config slot & enrichment hook (user key required) | PARTIALLY IMPLEMENTED |
| D5 | JustWatch GraphQL Availability | `indexers/justwatch/`, `jwgraph/` | Undocumented/changing private GraphQL schema | BLOCKED BY EXTERNAL DEPENDENCY |
| D6 | IMDb Scraping | `movies.py` (`imdb_list`) | HTML scraping fragile & against ToS | NOT LEGALLY REUSABLE |

## E. User, Playback & System Functionality
| # | Feature | Original Source | Migration Strategy | Status |
|---|---|---|---|---|
| E1 | Settings & Administration UI | `resources/settings.xml` (203 IDs) | Jellyfin Dashboard Plugin Config Page (`configPage.html`) + REST API | FULLY IMPLEMENTED (build + 117/117 tests green) |
| E2 | Caching & Invalidations | `cache.py`, `cachemeta.py`, `metacache.py` | Thread-safe `MemoryCacheService` with TTL, deduplication & selective clear | FULLY IMPLEMENTED (build + 117/117 tests green) |
| E3 | Playback Resolution & Handoff | `player.py`, `default.py` (`play`) | `.strm` virtual library generator + Jellyfin `IItemResolver` / direct stream endpoint + playback manifest | FULLY IMPLEMENTED (build + 117/117 tests green) |
| E4 | Library Export (`.strm` generation) | `ptw/libraries/libtools.py` (`movieToLibrary`, `tvshowToLibrary`) | `LibraryExportService` generating Jellyfin-native `.strm` + `.nfo` files! | FULLY IMPLEMENTED (build + 117/117 tests green) |
| E5 | Background Scheduled Sync & Cache Maintenance | `service.py` | Jellyfin `IScheduledTask` implementations (Cache Cleanup & Library Sync) | FULLY IMPLEMENTED (build + 117/117 tests green) |
| E6 | Companion Web UI (FanFilm Dark Theme matching Jellyfin) | `navigator.py` custom menus | Embedded HTML5/JS plugin config & explorer page accessible from Jellyfin Dashboard | FULLY IMPLEMENTED (build + 117/117 tests green) |
| E7 | Kodi Skin Views / `xbmcgui` Dialogs | `views.py`, `gui_utils.py`, `selectdialog.py` | Replaced by native Jellyfin Web/Android/Android TV UI + plugin pages | INCOMPATIBLE WITH JELLYFIN API |
| E8 | File Downloader (`downloader.py`) | `downloader.py`, `simpledownloader.py` | Out of scope for server-side streaming; Jellyfin handles local library media | NOT IMPLEMENTED |
