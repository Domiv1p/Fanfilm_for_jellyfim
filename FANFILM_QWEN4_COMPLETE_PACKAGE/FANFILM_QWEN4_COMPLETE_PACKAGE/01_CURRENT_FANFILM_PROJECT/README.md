# FanFilm for Jellyfin

A native, modular **Jellyfin 12.4** (`.NET 10`) recreation of the original Kodi **FanFilm** add-on ecosystem — with **zero Kodi dependency**.

```text
JELLYFIN INTERFACE + FANFILM FUNCTIONALITY + JELLYFIN PLAYBACK = FANFILM FOR JELLYFIN
```

## Highlights
- **Zero Kodi dependency:** Runs natively inside Jellyfin Server 12.4 (`net10.0`) as a single plugin ZIP.
- **Complete source audit preserved:** Original `mrknow/filmkodi` (`2017.04.05.1`) and authoritative Python 3 continuation `fanfilm/repository.fanfilm` (`2023.13.01.0` + `script.module.ptw`) audited and documented.
- **Unified Search & Catalog:** Movie & TV discovery, trending/popular/top-rated/upcoming/airing-today catalogs, deduplication, pagination, Polish/English diacritic-aware title normalization, persistent search history, and favorites.
- **Metadata Engine:** TMDb v3 client, Trakt v2 client, and **keyless public TVMaze client** (works out of the box with zero API key), all backed by a thread-safe TTL cache with singleflight request deduplication and 429 retry handling.
- **Modular Authorized Provider Architecture:**
  - `OpenMediaCatalogProvider`: Built-in Creative Commons open movies (Blender Foundation) for instant, legitimate verification.
  - `LocalLibrarySourceProvider`: Scans configured authorized local directories for movies and `SxxExx` episodes.
  - `CustomFeedSourceProvider`: Ingests user-configured authorized JSON or M3U/M3U8 feeds.
  - `ProviderRegistry`: Honestly catalogs all **50 audited legacy PL (19) and EN (31) scrapers** from original FanFilm with accurate migration statuses (no unauthorized scraping, no DRM/CAPTCHA/Cloudflare bypass, no embedded private API keys).
- **Multi-Client Jellyfin Playback (`.strm` + `.nfo`):** Exports authorized playable sources directly into a native Jellyfin library folder so items appear with posters, details, and native playback on **Desktop Web, Android, Android TV, and Tablets**.
- **Built-in Dashboard UI:** Dark Jellyfin-themed **Settings** (`configPage.html`) and **FanFilm Explorer** (`explorerPage.html`) pages.

## Quick Installation

### Linux
```bash
chmod +x scripts/install-linux.sh
./scripts/install-linux.sh /var/lib/jellyfin/plugins
sudo systemctl restart jellyfin
```

### Windows (PowerShell)
```powershell
.\scripts\install-windows.ps1
# Then restart Jellyfin Server
```

### Docker
Mount the extracted plugin folder (`builds/plugin-stage`) to `/config/plugins/FanFilm for Jellyfin` inside your Jellyfin 12.4 container (writable so Jellyfin can manage `meta.json`). See [test-environment/docker-compose.yml](test-environment/docker-compose.yml) for a ready-to-use example.

## Build, Test & Package
```bash
./scripts/build.sh
./scripts/test.sh
./scripts/package.sh 1.0.0.0
```

## Documentation
- [Environment Audit](docs/ENVIRONMENT_AUDIT.md)
- [Required User Inputs](docs/REQUIRED_USER_INPUTS.md)
- [Original Source Provenance](docs/ORIGINAL_SOURCE_PROVENANCE.md)
- [Original Source Architecture](docs/ORIGINAL_SOURCE_ARCHITECTURE.md)
- [Complete Feature Inventory](docs/FANFILM_COMPLETE_FEATURE_INVENTORY.md)
- [Migration Compatibility Matrix](docs/MIGRATION_COMPATIBILITY_MATRIX.md)
- [Dependency Inventory](docs/DEPENDENCY_INVENTORY.md)
- [Final Architecture](docs/FINAL_ARCHITECTURE.md)
- [Technical Decisions (ADR)](docs/TECHNICAL_DECISIONS.md)
- [Jellyfin API Compatibility](docs/JELLYFIN_API_COMPATIBILITY.md)
- [Playback Architecture](docs/PLAYBACK_ARCHITECTURE.md)
- [Frontend Integration](docs/FRONTEND_INTEGRATION.md)
- [Security Policy](docs/SECURITY.md)
- [Licenses & Attribution](docs/LICENSES.md)
- [Third-Party Services](docs/THIRD_PARTY_SERVICES.md)
- [Test Strategy](docs/TEST_STRATEGY.md)
- [Test Results](docs/TEST_RESULTS.md)

## License
Released under **GPL-3.0**. See [docs/LICENSES.md](docs/LICENSES.md).
