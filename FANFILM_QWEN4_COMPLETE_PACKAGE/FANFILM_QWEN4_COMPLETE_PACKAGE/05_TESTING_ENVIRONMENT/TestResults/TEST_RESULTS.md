# Test Results (`v2.0.0.0`)

**Date:** 2026-12-27  
**Branch:** `feature/complete-fanfilm-migration`  
**Environment:** Ubuntu 24.04.5 LTS x86_64, .NET SDK 10.0.115, Docker 29.10.0 (`jellyfin/jellyfin:12.4`)

## 1. Build Verification
- Command: `dotnet build FanFilm.sln -c Release --no-restore`
- Result: **SUCCEEDED — 0 Warning(s), 0 Error(s)** (6.26s)

## 2. Deterministic Unit & Security Tests (`FanFilm.Tests.Unit`)
- Command: `dotnet test FanFilm.sln -c Release --no-build --verbosity minimal`
- Result: **32/32 PASSED** (1s)
  - Core: `TitleNormalizer` (Unicode/Polish diacritics, SxxExx, year, filename safety), `CacheService` (singleflight concurrency, TTL expiry, prefix invalidation), `SearchHistoryStore` & `FavoritesStore` (disk persistence), `FanFilmSettings` (validation, secret redaction), `LibraryExportService` (movies + TV `tvshow.nfo` + `Specials` season 0 + episode `.nfo`).
  - Providers: `ProviderRegistry` (active + all 50 legacy PL/EN audited), `OpenMediaCatalogProvider` (explicit demo separation), `LocalLibrarySourceProvider` (movies, episodes, sidecar `.srt`/`.vtt` subtitles), `InternetArchiveProvider` (real schema parsing, MP4/SRT resolution, `Codec = null` when unknown), `SourceAggregator` (timeout & fault isolation).
  - Security (`SecurityAndV2Tests`):
    - `UrlSecurityValidator_BlocksSsrfVectors` (11 cases: `127.0.0.1`, `localhost`, `169.254.169.254`, `10.0.0.5`, `192.168.1.1`, `172.16.0.10`, `[::1]`, `file://`, `ftp://`, embedded credentials, public IP allowed).
    - `UrlSecurityValidator_AllowlistOverridesPrivateHostAndRedactsTokens`.
    - `HttpRetryHelper_BlocksRedirectToLoopbackAndOversizedPayload`.
    - `UserStateService_IsolatesUsersAndSanitizesPathTraversal`.

## 3. Integration Tests (`FanFilm.Tests.Integration`)
- Result: **1/1 PASSED** (209 ms)
  - `EndToEnd_Search_Catalog_CustomFeed_TvSeries_Resolve_Pipeline`: verified TMDb movie search, keyless TVMaze series search + seasons + episodes drilldown, demo catalog gating (`EnableDemoCatalog`), honest `missing-api-key` response (no fake demo fallback), SSRF-hardened custom M3U feed ingestion, source aggregation, and playback resolution handoff.

## 4. Live Network API Checks (Keyless Public Services)
- `api.tvmaze.com/search/shows?q=dark` → 10 results (`id: 17861`, `"Dark"`, `2017-12-01`, `Ended`).
- `api.tvmaze.com/shows/17861/seasons` → 3 seasons (`Season 1`, `episodeOrder: 10`).
- `archive.org/advancedsearch.php` (`feature_films` + `MPEG4`) → `numFound: 22490` real public-domain films.

## 5. Live Jellyfin 12.4 Docker Smoke & Auth Test (`v2.0.0.0`)
- Container: `jellyfin/jellyfin:12.4` bound strictly to `127.0.0.1:8096`
- Result: **PASSED**
  - `GET /health` → `Healthy` (**HTTP 200**) in **14s**
  - Loaded assemblies: all 8 DLLs (`FanFilm.Jellyfin.Plugin, Version=2.0.0.0`)
  - Log: `Loaded plugin: FanFilm for Jellyfin 2.0.0.0`
  - `ZERO FanFilm errors/exceptions!`
  - `GET /FanFilm/Status` → **HTTP 200**:
    `"Plugin":"FanFilm for Jellyfin","Version":"2.0.0","ActiveProviders":1,"RegisteredProviders":4,"TotalAuditedProviders":54,"EnableInternetArchiveProvider":true,"EnableDemoCatalog":false`
  - `GET /FanFilm/Diagnostics` (no token) → **HTTP 401** (auth enforced)
  - `GET /FanFilm/Sources?title=test` (no token) → **HTTP 401** (auth enforced)

## 6. Release Archive Integrity (`v2.0.0.0`)
- `unzip -t builds/FanFilm.Jellyfin.Plugin-2.0.0.0.zip` → **No errors detected** (`225K`)
- `unzip -t builds/FanFilm-for-Jellyfin-Release-2.0.0.0.zip` → **No errors detected** (`391K`)
- `v1.0.0.0` baseline archives preserved untouched alongside `backups/v1.0.0.0-baseline/`.
- SHA-256 hashes recorded in `builds/SHA256SUMS-2.0.0.0.txt`.

## 7. Client Compatibility Test Status
- Jellyfin 12.4 Server (Docker): **TESTED**
- Jellyfin Web (`explorerPage.html` v2 + inline HTML5 `<video>`): **IMPLEMENTED_NOT_VISUAL_TESTED** (headless VM has no browser session attached to authenticated Jellyfin instance)
- Android / Android TV / Tablet native apps: **NOT TESTED** (no Android emulator/device in VM; manual verification guide in `docs/ANDROID_TV_COMPATIBILITY.md`)
