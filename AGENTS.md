# AGENTS.md — FanFilm for Jellyfin

## Repository map
- `FANFILM_QWEN4_COMPLETE_PACKAGE/FANFILM_QWEN4_COMPLETE_PACKAGE/01_CURRENT_FANFILM_PROJECT/` — the C# solution (`FanFilm.sln`, 10 projects, net10.0, Jellyfin 12.4 / MediaBrowser 12.4.0.0 packages).
- `…/02_ORIGINAL_FANFILM_SOURCES/` — original FanFilm Python sources (reference only; `filmkodi` is flattened tracked files with a `.gitmodules` pointing at `mrknow/filmkodi`).
- `…/03_PREVIOUS_RELEASES/` — v1…v4 + `v5.1/FanFilm.Jellyfin.Plugin-5.1.0.zip`.
- `…/07_PACKAGE_INTEGRITY/SHA256SUMS.txt` — 2703 entries, self-reference excluded; regenerate with the walk-and-hash script (skip `.git` dirs and the file itself).
- `AUDIT_REPORT.md` (repo root) — independent V5 audit + §7 V5.1 addendum.

## Build / test
```bash
cd FANFILM_QWEN4_COMPLETE_PACKAGE/FANFILM_QWEN4_COMPLETE_PACKAGE/01_CURRENT_FANFILM_PROJECT
dotnet build FanFilm.sln -c Release   # 0 warnings, 0 errors expected
dotnet test  FanFilm.sln -c Release   # 117/117 (116 unit + 1 integration)
```
- Test project references the plugin csproj + `Jellyfin.Controller`/`Jellyfin.Model` runtime packages so DI tests exercise real registration code.
- Provider IDs use the `pl-` prefix (e.g. `pl-animezone`); `ProviderRegistry` exposes `GetAllDescriptors()` (not `.All`).

## Key conventions
- DI registration lives in `src/FanFilm.Jellyfin.Plugin/PluginServiceRegistrator.cs`; every service must be registered there AND covered by `tests/Unit/PluginServiceRegistratorTests.cs`.
- Version metadata is unified: `<Version>/<AssemblyVersion>/<FileVersion>/<InformationalVersion>` in the plugin csproj + `Version` strings in `FanFilmApiController` (Status/Diagnostics) must all match.
- Inventory: `src/FanFilm.Providers/CanonicalInventoryData.json` — 419 entries, statuses via `migrationStatus` (no duplicate ids).
- No embedded secrets; keys default to `string.Empty`.

## Version history
- v1.0.0.0 `ea7d20f` · v2.0.0.0 `e9629d3` · v3.0.0.0 `84e06d6` · v3.1.0.0 `828c8dd` (tags `v*-baseline`)
- v5.0.0 line: `feature/fanfilm-v5-rebuild` @ `4125d66`
- **v5.1.0 tag** on `feature/fanfilm-v5.1-cleanup` @ `c048360` (HEAD of this line)

## Gotchas
- `MediaBrowser.Common` does NOT contain `IServerApplicationHost`/`IPluginServiceRegistrator` in the 12.4 packages — use `MediaBrowser.Controller` types; tests pass `applicationHost: null!`.
- Smoke-testing the DI container outside xUnit: reference the plugin csproj + `Jellyfin.Controller`/`Jellyfin.Model` packages, call `PluginServiceRegistrator.RegisterServices(services, null!)`, then resolve services.
- SHA256SUMS regeneration must exclude the file itself (self-hash changes).
