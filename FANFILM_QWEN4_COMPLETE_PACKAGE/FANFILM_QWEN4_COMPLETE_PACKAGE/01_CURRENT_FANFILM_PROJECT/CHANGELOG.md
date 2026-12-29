# Changelog

## [5.1.0] - 2026-12-28
### Fixed
- **DI wiring gaps closed** (`PluginServiceRegistrator`): `IRemoteMetadataProvider<Movie, MovieInfo>` → `FanFilmMovieMetadataProvider`, `IRemoteMetadataProvider<Series, SeriesInfo>` → `FanFilmSeriesMetadataProvider`, `IRemoteImageProvider` → `FanFilmImageProvider`, and `IScheduledTask` → `CacheCleanupTask` are now registered (previously implemented but never registered — dead code at runtime).
- **2 xUnit1031 warnings eliminated**: `AnimeZone_DisabledBySettings_ReturnsNoSources` and `ResolverEngine_DisabledSettings_ReportDisabled` converted to async — build is now **0 warnings, 0 errors**.
- **`ILogger<T>` registration** added to the plugin DI path; verified by new tests.

### Added
- **`tests/Unit/PluginServiceRegistratorTests.cs`** (5 tests): proves the real DI container resolves all 8 source providers, both remote metadata providers, the image provider, the scheduled task, and the SSRF-guarded `HttpClient` factory.
- **Version unification**: `Version`/`AssemblyVersion`/`FileVersion`/`InformationalVersion` = `5.1.0` across the plugin; `Status` and `Diagnostics` endpoints report `5.1.0` (were `4.0.0` / `2.0.0`).
- **Live runtime smoke (network up)**: 8/8 — TVMaze search, AniList trending, Internet Archive browse, catalog categories, unified search, public-domain catalog, 8-provider registry, cache stats.
- **V5.1 release artifact**: `03_PREVIOUS_RELEASES/v5.1/FanFilm.Jellyfin.Plugin-5.1.0.zip` + manifest (hash recorded in `docs/RELEASE_ARTIFACT_HASHES.txt`).

### Changed
- **Test project**: added `ProjectReference` to the plugin and `MediaBrowser.Controller`/`Model` runtime packages so DI tests exercise the real registration code.
- **`filmkodi` submodule restored**: was an unreachable gitlink (`0162cde`, no `.gitmodules`, empty dir) — flattened to 1613 tracked files recovered from the verified source archive; `.gitmodules` documents upstream `mrknow/filmkodi`.
- **`SHA256SUMS.txt` regenerated**: 2703 entries, all verified (self-reference excluded).

### Tests
- **117/117 passing** (116 unit incl. 5 DI-wiring tests + 1 integration), Release, net10.0.

## [5.0.0] - 2026-12-28
### Added
- **V5 rebuild line** (`feature/fanfilm-v5-rebuild`): 111 unit tests + 1 integration test, full architecture audit, canonical inventory regeneration (419 entries), SSRF hardening, `.strm` export, favorites, search history, cache service, scheduled cleanup task, provider registry with 8 active sources.
- **Audit report** (`AUDIT_REPORT.md`): 14/14 claims verified, verdict GREEN.

## [4.0.0.0] - 2026-12-27
### Added
- **`ReleaseInfoParser`** (`FanFilm.Core`): lawful release/stream metadata parser extracted from `PTN/` / `source_utils.py` / `videoquality.py` (resolution, video/audio codecs, HDR/HDR10+/Dolby Vision incl. `.DV.`, Polish audio tags `PL Lektor`/`PL Dubbing`/`PL Napisy`, container, year, `SxxExx`). Wired live into `LocalLibrarySourceProvider`.
- **`MediaHostClassifier`** (`FanFilm.Core`): lawful URL pattern classifier (`DirectMedia`, `HlsManifest`, `OfficialOEmbed`, `InternetArchive`, `UnknownHttp`, `Invalid`), exposed at `GET /FanFilm/Url/Classify`.
- **`ConnectionTestService`** (`FanFilm.Metadata`): real keyless & authenticated diagnostics for TVMaze, AniList, Internet Archive, TMDb, Trakt, and OpenSubtitles (redacted credentials), exposed at `POST /FanFilm/Connections/Test`.
- **10-status canonical inventory refinement**: separated **`49` `DUPLICATE_ALIAS`** and **`21` `OBSOLETE`** entries out of `BLOCKED_LEGAL` (`BLOCKED_LEGAL`: 306 → **257**, `MIGRATED_AND_TESTED`: 37 → **39**).
- **`V4EcosystemTests`** (**57/57 total tests passing**, 0 warnings, 0 errors).
- **Real authenticated Jellyfin 12.4 Docker E2E verification**: completed Startup Wizard programmatically, obtained real `AccessToken`, and verified live HTTP 200 responses across **TVMaze**, **Internet Archive**, **AniList GraphQL**, **Vimeo oEmbed**, **Coverage**, **Inventory (420 entries)**, **Diagnostics**, **Providers/Health**, and **Url/Classify**.
- Docs: `FANFILM_V4_ARCHITECTURE.md`, `FANFILM_V4_TEST_REPORT.md`, `FANFILM_V4_KNOWN_LIMITATIONS.md`.

## [3.1.0.0] - 2026-12-27 (preserved baseline, tag `v3.1.0.0-baseline`, commit `828c8dd`)
- Second-pass source audit of all 321 `BLOCKED_LEGAL` entries, `OfficialOEmbedResolver` (Vimeo/Dailymotion/YouTube).

## [3.0.0.0] - 2026-12-27 (preserved baseline, tag `v3.0.0.0-baseline`, commit `84e06d6`)
- Complete 428→420 canonical inventory, `AniListClient`, `TheXemClient`, `SubtitlesService`, `TrailerService`.

## [2.0.0.0] - 2026-12-27 (preserved baseline, tag `v2.0.0.0-baseline`, commit `e9629d3`)
- `InternetArchiveProvider`, SSRF hardening, per-user state, TVMaze seasons/schedule, Range stream relay, Explorer v2.

## [1.0.0.0] - 2026-12-27 (preserved baseline, tag `v1.0.0.0-baseline`, commit `ea7d20f`)
- Initial native Jellyfin 12.4 (`net10.0`) plugin implementation.
