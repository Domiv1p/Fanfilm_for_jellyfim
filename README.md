# FanFilm for Jellyfin

Native **Jellyfin 12.4** plugin that recreates [FanFilm](https://github.com/mrknow/filmkodi) (the Kodi video plugin) without any Kodi dependency: movie/TV discovery catalogs, unified search, metadata providers, modular source providers, playback resolution, and `.strm` library export.

- **Version:** 5.1.0 · **Target:** Jellyfin Server 12.4 (`net10.0`) · **License:** GPL-3.0
- **Full docs:** `FANFILM_QWEN4_COMPLETE_PACKAGE/FANFILM_QWEN4_COMPLETE_PACKAGE/01_CURRENT_FANFILM_PROJECT/README.md`
- **Release audit:** `AUDIT_REPORT.md` (independent, 14/14 claims verified)
- **Release artifact:** `FANFILM_QWEN4_COMPLETE_PACKAGE/…/03_PREVIOUS_RELEASES/v5.1/FanFilm.Jellyfin.Plugin-5.1.0.zip`

## Quick start

```bash
dotnet build FANFILM_QWEN4_COMPLETE_PACKAGE/FANFILM_QWEN4_COMPLETE_PACKAGE/01_CURRENT_FANFILM_PROJECT/FanFilm.sln -c Release
dotnet test  FANFILM_QWEN4_COMPLETE_PACKAGE/FANFILM_QWEN4_COMPLETE_PACKAGE/01_CURRENT_FANFILM_PROJECT/FanFilm.sln -c Release
```

Install the zip from *Dashboard → Plugins → Install from zip* (or place the DLLs in the Jellyfin plugins folder), then configure API keys under *Dashboard → Plugins → FanFilm for Jellyfin*.

## Repository layout

| Path | Contents |
|---|---|
| `FANFILM_QWEN4_COMPLETE_PACKAGE/…/01_CURRENT_FANFILM_PROJECT` | The C# solution (10 projects, 117 tests) |
| `FANFILM_QWEN4_COMPLETE_PACKAGE/…/02_ORIGINAL_FANFILM_SOURCES` | Original FanFilm Python sources (reference) |
| `FANFILM_QWEN4_COMPLETE_PACKAGE/…/03_PREVIOUS_RELEASES` | Release artifacts v1 → v5.1 |
| `FANFILM_QWEN4_COMPLETE_PACKAGE/…/04_MIGRATION_REPORTS` | Migration/audit reports |
| `FANFILM_QWEN4_COMPLETE_PACKAGE/…/07_PACKAGE_INTEGRITY` | `SHA256SUMS.txt` (2703 entries, verified) |
| `AUDIT_REPORT.md` | Independent V5 release audit |
