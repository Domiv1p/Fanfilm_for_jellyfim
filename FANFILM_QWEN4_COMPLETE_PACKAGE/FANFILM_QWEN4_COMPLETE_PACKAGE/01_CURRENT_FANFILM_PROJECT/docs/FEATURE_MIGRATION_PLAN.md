# Feature Migration Plan

Ordered execution plan for building **FanFilm for Jellyfin**:

1. **Core Library (`FanFilm.Core`):** Domain models (MediaItem, Movie, Series, Season, Episode, SearchQuery, SourceResult, PlaybackSession, ProviderInfo, CatalogCategory), `TitleNormalizer` (ported clean title & year/episode matching from `cleantitle.py`), `CacheService` (TTL, deduplication, selective invalidation), `RetryPolicy` / resilient HTTP helper, `SearchHistoryStore`, `FavoritesStore`.
2. **Configuration (`FanFilm.Configuration`):** Strongly-typed settings model covering all relevant original FanFilm categories (general/language, TMDb/Trakt/Fanart/OpenSubtitles credentials with redaction in logs, provider toggles, source quality/language filtering & sorting, caching TTLs, `.strm` library export path, logging level).
3. **Metadata Engine (`FanFilm.Metadata`):** `TmdbClient` (v3 REST API), `TvMazeClient` (public keyless TV/episode API), `TraktClient` (optional API client for lists/calendar/scrobble), `MetadataService` orchestrating caching, rate-limit backoff, deduplication, and normalization.
4. **Provider System (`FanFilm.Providers`):** `ISourceProvider`, `SourceAggregator` (parallel fan-out, per-provider timeout, error isolation, quality/language scoring & ranking), `ProviderRegistry` (tracks migrated providers + honest catalog of all 50 audited legacy PL/EN providers), `LocalLibrarySourceProvider`, `CustomFeedSourceProvider` (JSON/M3U), `OpenMediaCatalogProvider` (legitimate Creative Commons demo streams).
5. **Search & Catalog (`FanFilm.Search`, `FanFilm.Catalog`):** Unified movie/TV/season/episode search with alternate titles, pagination, duplicate detection, history recording, and catalog discovery (trending, popular, top rated, upcoming, genres, years, languages, certifications, networks, calendars).
6. **Playback & Library Export (`FanFilm.Playback`):** Playback resolution handoff returning Jellyfin-compatible direct play / HLS stream descriptors, subtitle entries, and `.strm` + `.nfo` library exporter so discovered items appear directly in native Jellyfin libraries on Web, Android, and Android TV!
7. **Jellyfin Native Plugin (`FanFilm.Jellyfin.Plugin`):** Targeting Jellyfin **12.4** (`net10.0`):
   - `Plugin` entry point (`BasePlugin<PluginConfiguration>`, `IHasWebPages`)
   - `PluginServiceRegistrator` (`IPluginServiceRegistrator`) registering singleton services into Jellyfin DI
   - `FanFilmApiController` REST API under `/FanFilm/...` (search, catalog, metadata, providers, sources, playback resolve, history, favorites, library `.strm` export, cache clear, health/status)
   - `FanFilmMovieMetadataProvider` & `FanFilmSeriesMetadataProvider` (`IRemoteMetadataProvider`)
   - `FanFilmMovieImageProvider` & `FanFilmSeriesImageProvider` (`IRemoteImageProvider`)
   - `CacheCleanupTask` & `LibrarySyncTask` (`IScheduledTask`)
   - Embedded `configPage.html` (settings + secret-safe credential UI) and `explorerPage.html` (dark Jellyfin-themed interactive FanFilm Catalog, Search, Source Selector & Library Export UI inside Dashboard!)
8. **Automated Tests:** Unit tests (`tests/Unit`), integration tests (`tests/Integration`), and real isolated Docker Jellyfin 12.4 smoke/plugin-load test (`test-environment/docker-compose.yml`).
9. **Packaging & Release:** Reproducible build script, plugin ZIP with `meta.json`, install scripts (Linux/Windows/Docker), full release archive in `builds/`.
