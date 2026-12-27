# Baseline Audit (`v1.0.0.0` / commit `ea7d20f`)

**Date:** 2026-12-27  
**Branch:** `feature/complete-fanfilm-migration` (branched from `ea7d20f`, tagged `v1.0.0.0-baseline`)  
**Backup Location:** `backups/v1.0.0.0-baseline/`  
**Artifact Hashes:** See `docs/RELEASE_ARTIFACT_HASHES.txt`.

## Re-Verified Baseline Claims
| Claim | Re-Verification Result |
|---|---|
| `git status` clean at `ea7d20f` | **CONFIRMED** |
| Release build (`net10.0`) | **CONFIRMED** — 0 warnings, 0 errors (13.19s) |
| Unit tests (`FanFilm.Tests.Unit`) | **CONFIRMED** — 15/15 passed |
| Integration tests (`FanFilm.Tests.Integration`) | **CONFIRMED** — 1/1 passed |
| `v1.0.0.0` archives preserved untouched | **CONFIRMED** — backed up + SHA-256 recorded |

## Confirmed Real Gaps Targeted for `v2.0.0.0`
1. **SSRF / URL / Redirect / Size-limit Hardening:** `CustomFeedSourceProvider` and `HttpRetryHelper` lacked DNS/IP private-range blocking, redirect re-validation, and response byte limits.
2. **Real Keyless Live Movie Provider:** `OpenMediaCatalogProvider` only had 4 demo films and was mixed into catalogs by default. Need to:
   - Strictly separate & flag `IsDemo = true` (disabled by default in production or explicitly labeled/isolated).
   - Add a **real, legal, keyless public-domain movie provider** (`InternetArchiveProvider` using `archive.org/advancedsearch.php` + `/metadata/{id}` — 22,490+ feature films with real MP4 streams!).
3. **Full TV Series / Season / Episode / Schedule Support:** `TvMazeClient` lacked `GetShowDetailsAsync`, `GetSeasonsAsync`, and `GetScheduleAsync` (airing today / upcoming episodes), and `LibraryExportService` lacked `tvshow.nfo` & episode `.nfo` generation.
4. **Provider Health Checks & Metadata Integrity:** Missing `IProviderHealthCheck` endpoint (`/FanFilm/Providers/Health`) and honest status reporting when API keys (TMDb/Trakt) are absent.
5. **Real Playback Stream Endpoint:** Only `.strm` export and raw URL resolve existed. Need an authenticated, safe HTTP stream/relay endpoint (`GET /FanFilm/Stream/{sourceId}`) supporting **HTTP Range requests (seek/pause/resume)** and proper MIME types for Jellyfin Web + clients.
6. **Per-User State Isolation:** `SearchHistoryStore` and `FavoritesStore` shared a single global JSON file across all users instead of isolating by Jellyfin `UserId`.
7. **TV/D-Pad-Friendly Web UI:** `explorerPage.html` lacked season→episode navigation, integrated HTML5 `<video>` playback controls, favorites management, search history UI, provider health panel, and keyboard/D-pad focus navigation for Android TV browsers.
8. **Missing Documentation Files:** Need `docs/FEATURE_PARITY_MATRIX.md`, `docs/PROVIDER_COMPATIBILITY_MATRIX.md`, `docs/INSTALLATION_WINDOWS.md`, `docs/INSTALLATION_LINUX.md`, `docs/INSTALLATION_DOCKER.md`, `docs/ANDROID_TV_COMPATIBILITY.md`, `docs/KNOWN_LIMITATIONS.md`.
