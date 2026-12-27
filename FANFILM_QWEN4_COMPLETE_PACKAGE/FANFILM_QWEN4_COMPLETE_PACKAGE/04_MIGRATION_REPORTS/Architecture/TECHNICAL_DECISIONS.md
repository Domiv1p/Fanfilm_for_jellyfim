# Technical Decisions Log (ADR)

1. **ADR-001: Target Jellyfin 12.4 (`net10.0`)**  
   Verified `jellyfin/jellyfin` latest stable release on GitHub is `v12.4` (2026-10-26), `Jellyfin.Controller 12.4.0` on NuGet targets `net10.0`, and `jellyfin/jellyfin:12.4` is available on Docker Hub. Environment has `.NET SDK 10.0.115`.

2. **ADR-002: Pure C# / .NET 10 Modular Architecture**  
   No Kodi runtime, no embedded Python subprocess. Single plugin ZIP deployment on Windows, Linux, and Docker.

3. **ADR-003: Exclude Obfuscated Embedded API Keys**  
   `script.module.ptw/lib/ptw/libraries/apis.py` embeds obfuscated private API keys. Per security policy, zero embedded keys are included. Users supply keys via plugin settings; TVMaze (keyless public API) and OpenMediaCatalogProvider work out of the box with zero keys.

4. **ADR-004: Hybrid Jellyfin UI Strategy (Dashboard Pages + Native `.strm` Libraries)**  
   Jellyfin plugins cannot inject arbitrary top-level sidebar menus into stock Android TV / mobile clients without fragile frontend patches. Therefore:
   - Administrative settings & interactive catalog explorer live inside supported Jellyfin Dashboard plugin pages (`IHasWebPages`).
   - `.strm` + `.nfo` export writes discovered authorized media directly into a Jellyfin library folder so movies/series/episodes appear **natively** with posters, descriptions, and native playback on **Web, Android, and Android TV**.

5. **ADR-005: Strict Ethical & Legal Provider Boundary**  
   Third-party unauthorized scrapers and Cloudflare/DRM/CAPTCHA bypass modules from the original FanFilm are NOT migrated as active scrapers. They are accurately cataloged in `ProviderRegistry` with honest status codes (`NotLegallyReusable` / `BlockedByExternalDependency`).

6. **ADR-006: GPL-3.0 License**  
   Matches original `plugin.video.fanfilm/LICENSE.txt` and `jellyfin/jellyfin-plugin-template`.
