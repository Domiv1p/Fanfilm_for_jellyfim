# Android TV, Android & Tablet Compatibility

## Verification Status (Honest Reporting)
| Client | Status | Notes |
|---|---|---|
| **Jellyfin 12.4 Server (Docker)** | **TESTED** | All 8 assemblies loaded, `/FanFilm/Status` HTTP 200 |
| **Jellyfin Web (Explorer v2 + inline HTML5 `<video>`)** | **IMPLEMENTED_NOT_VISUAL_TESTED** | D-pad focus rings, `tabindex`, tabs, details, series→episodes, inline player, Range stream endpoint |
| **Android TV (native app)** | **NOT TESTED (no device/emulator in VM)** | Supported path is `.strm` + `.nfo` library export (100% native ExoPlayer/leanback UI!) |
| **Android phone / Tablet (native app)** | **NOT TESTED (no device/emulator in VM)** | Supported path is `.strm` + `.nfo` library export |

## How Android TV Works with FanFilm for Jellyfin
Stock Jellyfin Android TV cannot inject arbitrary third-party plugin menus or custom JS. The **officially supported** Android TV workflow is:
1. Open **FanFilm Explorer** in a web browser (desktop/phone) and discover authorized movies or TV episodes.
2. Click **Export .strm** on the desired source (writes standard `.strm` + `movie.nfo` / `tvshow.nfo` / `episode.nfo`).
3. Add that export folder as a standard Jellyfin library once.
4. On **Android TV**, browse poster grids, seasons, episodes, details, and play natively with the remote control!

## Manual Verification Procedure (for User's Android TV)
1. Configure `StrmExportPath` in FanFilm Settings and add it to Jellyfin Libraries.
2. Export 1 Public Domain movie and 1 episode via FanFilm Explorer.
3. Run **Scan All Libraries** in Jellyfin.
4. Open Jellyfin on Android TV → verify poster, title, description, play/pause/seek, and return navigation.
