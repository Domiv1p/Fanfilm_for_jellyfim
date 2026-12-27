# Test Strategy

## Test Layers
1. **Unit Tests (`tests/Unit`):**
   - `CoreTests`: `TitleNormalizer` (Unicode/Polish diacritics, SxxExx, year, filename sanitization), `CacheService` (singleflight concurrency, TTL expiry, prefix invalidation), `SearchHistoryStore` & `FavoritesStore` (disk persistence, hit counts, filtering), `FanFilmSettings` (validation, secret redaction), `LibraryExportService` (`.strm` & `.nfo` XML escaping).
   - `ProviderTests`: `ProviderRegistry` (2 active + all 50 legacy audited PL/EN entries), `OpenMediaCatalogProvider`, `LocalLibrarySourceProvider`, `SourceAggregator` (fault tolerance, timeout isolation).
2. **Integration Tests (`tests/Integration`):**
   - `PipelineIntegrationTests`: Full mocked-HTTP end-to-end test covering TMDb search + OpenMedia deduplication, keyless TVMaze fallback, open-media catalog browsing, custom M3U feed ingestion, source aggregation, and playback resolution handoff.
3. **Real Jellyfin 12.4 Docker Smoke Test (`test-environment/docker-compose.yml`):**
   - Runs isolated `jellyfin/jellyfin:12.4` bound to `127.0.0.1:8096` with the published plugin mounted read-only.
   - Verifies server startup, plugin assembly load without errors, and live HTTP response from `/FanFilm/Status`.
