# Installation Guide — Windows

## Requirements
- **Jellyfin Server 12.4** (or compatible `net10.0` release).
- PowerShell 5.1+ or PowerShell 7+.

## Fresh Install (`v2.0.0.0`)
1. Extract `FanFilm-for-Jellyfin-Release-2.0.0.0.zip` (or download `FanFilm.Jellyfin.Plugin-2.0.0.0.zip` into `builds\`).
2. Run:
   ```powershell
   .\scripts\install-windows.ps1
   ```
3. Restart Jellyfin Server (Services → Jellyfin Server → Restart, or tray menu).
4. Open **Dashboard → Plugins → FanFilm for Jellyfin** to configure optional TMDb/Trakt keys, local library paths, custom feeds, and `StrmExportPath`.

## Upgrade from `v1.0.0.0`
1. Stop Jellyfin Server.
2. Back up `%ProgramData%\Jellyfin\Server\plugins\FanFilm for Jellyfin`.
3. Run `.\scripts\install-windows.ps1` with `FanFilm.Jellyfin.Plugin-2.0.0.0.zip`.
4. Start Jellyfin Server. Existing XML settings are preserved; new v2 fields use safe defaults (`EnableDemoCatalog = false`, `EnableInternetArchiveProvider = true`).

## Rollback to `v1.0.0.0`
1. Stop Jellyfin Server.
2. Replace the plugin folder with your backup or extract `FanFilm.Jellyfin.Plugin-1.0.0.0.zip` into `%ProgramData%\Jellyfin\Server\plugins\FanFilm for Jellyfin`.
3. Start Jellyfin Server.

## Uninstall
Stop Jellyfin Server and delete `%ProgramData%\Jellyfin\Server\plugins\FanFilm for Jellyfin`.
