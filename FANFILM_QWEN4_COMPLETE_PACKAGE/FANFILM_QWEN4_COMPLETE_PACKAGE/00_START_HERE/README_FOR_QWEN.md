# README FOR QWEN 4 — FanFilm for Jellyfin (`v4.0.0.0` Handoff Package)

> **CRITICAL WARNING:** Do **NOT** trust status labels, counts, or previous reports blindly. Independently inspect the actual C# implementation, original Python source trees, tests, and build outputs before claiming any feature works.

## 1. What FanFilm Originally Is
**FanFilm** is a Polish/English Kodi video add-on ecosystem (`mrknow/filmkodi` `2017.04.05.1`, continued by `fanfilm/repository.fanfilm` `2023.13.01.0` + `script.module.ptw` `2023.13.01.0`) providing movie/TV discovery, search, metadata, catalogs, source aggregation, and playback inside Kodi.

## 2. Migration Goal
Recreate the achievable, lawful **FanFilm** functionality natively inside **Jellyfin Server 12.4 (`net10.0`)** with **zero Kodi dependency**:
- No Kodi installation, process, resolver, or add-on required.
- Jellyfin remains the sole media platform.
- Preserve strict legal/security boundaries: no DRM/paywall/CAPTCHA/anti-bot bypass, no stolen or embedded private API keys.

## 3. Package Identity & Source Metadata
- **Project version:** `4.0.0.0`
- **Source branch:** `feature/fanfilm-complete-ecosystem-v4`
- **Commit hash:** `db6326da0c49a8aab3612649bd2687f64fda0ace` (`db6326d`)
- **Preserved Git tags:** `v1.0.0.0-baseline` (`ea7d20f`), `v2.0.0.0-baseline` (`e9629d3`), `v3.0.0.0-baseline` (`84e06d6`), `v3.1.0.0-baseline` (`828c8dd`)
- **Original repository path:** `/home/antigravity/FanFilm-for-Jellyfin`
- **Packaging date (UTC):** `2026-12-27`
- **Target framework:** `.NET 10` (`net10.0`) / **Jellyfin Server `12.4.0`**
- **Build configuration:** `Release`

## 4. Directory Map
| Folder | Contents |
|---|---|
| `00_START_HERE/` | This README, `PACKAGE_MANIFEST.json`, `PROJECT_STATUS.md`, `IMPORTANT_INSTRUCTIONS.md` |
| `01_CURRENT_FANFILM_PROJECT/` | Complete editable `FanFilm.sln` (`src/`, `tests/`, `scripts/`, `docs/`, `test-environment/docker-compose.yml`) + full Git history bundle (`git-history/fanfilm-for-jellyfin.bundle`) |
| `02_ORIGINAL_FANFILM_SOURCES/` | Untouched `filmkodi/` (`mrknow/filmkodi`), `repository.fanfilm/` (`plugin.video.fanfilm-2023.13.01.0` + `zips19/`), and `script.module.ptw/` (`2023.13.01.0`, with `apis.py` excluded — see `07_PACKAGE_INTEGRITY/EXCLUDED_FILES.md`) |
| `03_PREVIOUS_RELEASES/` | All 5 preserved releases (`v1`, `v2`, `v3`, `v3.1`, `v4`): plugin ZIPs, full release ZIPs, manifests, SHA-256 checksums |
| `04_MIGRATION_REPORTS/` | Architecture docs, `CanonicalInventoryData.json`, `PROVIDER_COMPLETE_MIGRATION_MATRIX.md`, `PROVIDER_MIGRATION_COVERAGE.json`, second-pass 321-entry audit, known limitations |
| `05_TESTING_ENVIRONMENT/` | `docker-compose.yml`, Jellyfin install/compatibility guides, build/test scripts, test reports |
| `06_API_AND_CONFIGURATION/` | Endpoint reference, safe placeholder config (`appsettings.example.json`, `plugin-config.example.xml`), curl/Python examples |
| `07_PACKAGE_INTEGRITY/` | `SHA256SUMS.txt`, `FILE_INVENTORY.txt`, `EXCLUDED_FILES.md` |

## 5. Where Code Lives
- **Original Python source:** `02_ORIGINAL_FANFILM_SOURCES/`
  - Modern PL/EN scrapers: `repository.fanfilm/plugin.video.fanfilm-2023.13.01.0/resources/lib/sources/`
  - Modern indexers: `repository.fanfilm/plugin.video.fanfilm-2023.13.01.0/resources/lib/indexers/`
  - Shared PTW libraries: `script.module.ptw/script.module.ptw-2023.13.01.0/lib/ptw/libraries/`
  - Legacy 2017 FanFilm, MrKnow hosts & `urlresolver9`: `filmkodi/`
- **Current C# implementation:** `01_CURRENT_FANFILM_PROJECT/src/`
  - `FanFilm.Core/`: models, `TitleNormalizer`, `ReleaseInfoParser`, `MediaHostClassifier`, `CacheService`, `UrlSecurityValidator`, `HttpRetryHelper`, `UserStateService`
  - `FanFilm.Configuration/`: `FanFilmSettings`
  - `FanFilm.Metadata/`: `TmdbClient`, `TvMazeClient`, `TraktClient`, `AniListClient`, `TheXemClient`, `SubtitlesService`, `TrailerService`, `OfficialOEmbedResolver`, `ConnectionTestService`, `MetadataService`
  - `FanFilm.Providers/`: `ISourceProvider`, `SourceAggregator`, `InternetArchiveProvider`, `LocalLibrarySourceProvider`, `CustomFeedSourceProvider`, `OpenMediaCatalogProvider` (demo, off by default), `ProviderRegistry`, `CanonicalInventoryLoader`, `CanonicalInventoryData.json`
  - `FanFilm.Search/`, `FanFilm.Catalog/`, `FanFilm.Playback/`, `FanFilm.Jellyfin.Plugin/`

## 6. How Provider Inventory Works
`01_CURRENT_FANFILM_PROJECT/scripts/build_canonical_inventory.py` recursively scanned **428** raw Python files across the 3 original source trees → **420** unique canonical entries embedded in `FanFilm.Providers.dll` (`CanonicalInventoryData.json`) and served live at `GET /FanFilm/Coverage` and `GET /FanFilm/Inventory`.

Last reported `v4.0.0.0` distribution (verify directly in `CanonicalInventoryData.json`):
- `MIGRATED_AND_TESTED`: **39**
- `PARTIALLY_MIGRATED`: **3** (`channels`, `player`, `youtubedl`)
- `NEEDS_AUTHENTICATION`: **21**
- `NEEDS_USER_CONFIGURATION`: **7**
- `DUPLICATE_ALIAS`: **49**
- `OBSOLETE`: **21**
- `UNAVAILABLE_EXTERNAL_SERVICE`: **4**
- `BLOCKED_TECHNICAL`: **19**
- `BLOCKED_LEGAL`: **257**

## 7. Build, Test & Run in Jellyfin 12.4
```bash
cd 01_CURRENT_FANFILM_PROJECT

# Restore, build (Release, net10.0), and run all 57 tests
./scripts/build.sh
./scripts/test.sh

# Package plugin ZIP + manifest.json + release archive
./scripts/package.sh 4.0.0.0

# Restore full Git history if needed
git clone git-history/fanfilm-for-jellyfin.bundle restored-repo
```

To launch an isolated Jellyfin 12.4 test server (localhost only):
1. Copy `03_PREVIOUS_RELEASES/v4/FanFilm.Jellyfin.Plugin-4.0.0.0.zip` and extract it to a writable folder (Jellyfin writes `meta.json` on startup — do NOT mount `:ro`).
2. Start `docker compose -f 05_TESTING_ENVIRONMENT/Docker/docker-compose.yml up -d`.
3. Wait until `curl http://127.0.0.1:8096/health` returns `Healthy` (not `Degraded`).
4. Complete the Startup Wizard via `POST /Startup/Configuration`, `GET /Startup/FirstUser`, `POST /Startup/User`, `POST /Startup/Complete`.
5. Authenticate with `Authorization: MediaBrowser Client="...", Device="...", DeviceId="...", Version="4.0.0"` on `POST /Users/AuthenticateByName`.
6. Call endpoints with `, Token="<AccessToken>"` appended to the `Authorization` header.

## 8. What Actually Worked vs What Was Not Verified
- **Verified live (v4.0.0.0):** `dotnet build` (`0` warnings, `0` errors), **57/57** tests, live authenticated Jellyfin 12.4 Docker E2E across 12 endpoints (`Status`, `Coverage`, `Inventory`, `Categories`, `Providers`, `Providers/Health`, `Diagnostics`, `Url/Classify`, **live Vimeo oEmbed**, **live TVMaze**, **live Internet Archive**, **live AniList GraphQL**, `Connections/Test`).
- **Not verified in this headless VM:** visual browser rendering of `explorerPage.html` v2 / `configPage.html` v2, native Android / Android TV / Tablet playback, live authenticated TMDb/Trakt/OpenSubtitles (no embedded keys).

## 9. External APIs Requiring User Credentials
- **Keyless (work out of the box):** Internet Archive, TVMaze, AniList, TheXEM, Vimeo oEmbed, Dailymotion oEmbed.
- **User API key / account required:** TMDb v3, Trakt v2, OpenSubtitles REST v1, Fanart.tv.
