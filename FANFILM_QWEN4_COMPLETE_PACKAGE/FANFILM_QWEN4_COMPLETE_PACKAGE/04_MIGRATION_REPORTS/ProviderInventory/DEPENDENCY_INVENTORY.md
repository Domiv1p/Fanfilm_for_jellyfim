# Dependency Inventory

## Original FanFilm (`plugin.video.fanfilm-2023.13.01.0`) Dependencies
| Dependency | Type | Replacement in FanFilm for Jellyfin |
|---|---|---|
| `xbmc.python` 3.0.0 | Kodi runtime | Removed — replaced by .NET 10 runtime hosted directly inside Jellyfin |
| `script.module.ptw` | Kodi Python module | Rewritten as clean modular C# class libraries (`FanFilm.Core`, `FanFilm.Metadata`, `FanFilm.Providers`, etc.) |
| `script.module.resolveurl` | Host resolver addon | Excluded — third-party hoster/anti-bot resolver not legally/technically reusable |
| `script.module.requests` | HTTP client | Replaced by `System.Net.Http.HttpClient` with TLS verification enabled |
| `script.module.beautifulsoup4` | HTML parser | Not required (structured JSON APIs: TMDb, Trakt, TVMaze, M3U/JSON feeds) |
| `script.module.kodi-six` / `six` / `future` | Py2/3 shims | Removed |
| `script.module.pyxbmct` | Kodi GUI | Replaced by Jellyfin Plugin Dashboard HTML5/JS UI & native Jellyfin REST API |
| `script.module.js2py` / `pyjsparser` | JS obfuscation eval | Removed (security & anti-bot policy) |
| `script.fanfilm.metadata` | Kodi metadata addon | Replaced by `FanFilm.Metadata` + Jellyfin native metadata pipeline |
| `plugin.video.youtube` | Trailer playback | Replaced by URL metadata links (no Kodi addon dependency) |

## New Implementation (.NET 10) Dependencies
| Package | Version | License | Scope |
|---|---|---|---|
| `Jellyfin.Controller` | `12.4.0` | GPL-2.0-only | Plugin compile-time (`ExcludeAssets=runtime`) |
| `Jellyfin.Model` | `12.4.0` | GPL-2.0-only | Plugin compile-time (`ExcludeAssets=runtime`) |
| `Microsoft.NET.Test.Sdk` | latest stable | MIT | Test projects only |
| `xunit` / `xunit.runner.visualstudio` | latest stable | Apache-2.0 | Test projects only |
| `System.Text.Json` / `System.Net.Http` | BCL (.NET 10) | MIT | Built-in, zero extra packages |
