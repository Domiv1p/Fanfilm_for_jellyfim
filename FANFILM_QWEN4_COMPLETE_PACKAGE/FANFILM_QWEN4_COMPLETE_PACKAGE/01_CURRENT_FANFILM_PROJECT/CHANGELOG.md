# Changelog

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
