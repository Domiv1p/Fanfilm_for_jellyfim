# Project State

**Last Updated:** 2026-12-28
**Branch:** `feature/fanfilm-v5.1-cleanup` (off `feature/fanfilm-v5-rebuild`)
**Preserved Baselines:** `v1.0.0.0` (`ea7d20f`), `v2.0.0.0` (`e9629d3`), `v3.0.0.0` (`84e06d6`), `v3.1.0.0` (`828c8dd`)
**Current Version:** **`5.1.0`** (AssemblyVersion `5.1.0.0`)

## Canonical Coverage (419 Unique Entries)
- `MIGRATED_AND_TESTED`: **33**
- `PARTIALLY_MIGRATED`: **2**
- `NEEDS_AUTHENTICATION`: **17**
- `NEEDS_USER_CONFIGURATION`: **4**
- `UNAVAILABLE_EXTERNAL_SERVICE`: **22**
- `BLOCKED_TECHNICAL`: **21**
- `BLOCKED_LEGAL`: **320**

## Verified Status (V5.1)
- Release build (`net10.0`): **0 Warning(s), 0 Error(s)**
- Unit tests: **116/116 PASSED** (incl. 5 DI-wiring tests)
- Integration tests: **1/1 PASSED**
- Live runtime smoke (network up): **8/8** — TVMaze search, AniList trending, Internet Archive browse, catalog categories, unified search, public-domain catalog, 8-provider registry, cache stats
- DI wiring proven: 8 source providers + 2 metadata providers + image provider + scheduled task + SSRF-guarded HttpClient
- Artifacts: `03_PREVIOUS_RELEASES/v5.1/FanFilm.Jellyfin.Plugin-5.1.0.zip` (hash in `docs/RELEASE_ARTIFACT_HASHES.txt`)
- Inventory: `src/FanFilm.Providers/CanonicalInventoryData.json` (419 entries, no duplicate ids)
- filmkodi submodule: restored/flattened (1613 files, `.gitmodules` documents upstream)
- `SHA256SUMS.txt`: 2703 entries, all verified
