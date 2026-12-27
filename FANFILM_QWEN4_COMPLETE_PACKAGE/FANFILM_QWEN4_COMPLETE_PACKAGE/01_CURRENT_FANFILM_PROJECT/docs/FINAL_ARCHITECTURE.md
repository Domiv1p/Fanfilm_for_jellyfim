# Final Architecture

## Architecture Decision: Full C# / .NET 10 Modular Native Jellyfin Plugin

### Options Evaluated
| Criterion | Full C# / .NET 10 Native Plugin | Python Core + C# Adapter | Independent Companion Service |
|---|---|---|---|
| **Compatibility with Jellyfin 12.4** | Excellent (native DI, `net10.0`, zero IPC) | Fragile (requires Python runtime inside server container) | Good, but requires extra container/port |
| **Deployment Simplicity** | **Single plugin ZIP** — works on Windows, Linux, Docker | Complex (two runtimes + subprocess management) | Complex (reverse proxy / separate service) |
| **Performance** | High (in-process async, `HttpClient`, shared memory cache) | IPC/serialization overhead | Network hop overhead |
| **Maintainability** | Single language, strict typing, xUnit test suite | Dual toolchain | Dual deployment |
| **Provider Portability** | Clean `ISourceProvider` interface; optional external HTTP feeds | Only helps if reusing unauthorized Python scrapers | Similar |
| **Long-term Maintenance** | Excellent | Poor | Medium |

### Decision
**Full C# / .NET 10 modular solution** (`FanFilm.sln`). Because the original Python scrapers rely on Kodi modules (`xbmc*`), legacy anti-bot shims, and obfuscated private keys, keeping a Python runtime would add major deployment complexity with zero legitimate benefit. Rewriting the clean business logic in .NET 10 delivers native Jellyfin 12.4 performance, single-ZIP installation across Windows/Linux/Docker, and zero Kodi dependency.

## Solution Structure
```text
FanFilm-for-Jellyfin/
├── FanFilm.sln
├── src/
│   ├── FanFilm.Core/             # Domain models, cache, title normalizer, history, favorites, HTTP resilience
│   ├── FanFilm.Configuration/    # Settings model, redaction, validation
│   ├── FanFilm.Metadata/         # TMDb v3, TVMaze (keyless), Trakt clients & MetadataService
│   ├── FanFilm.Providers/        # ISourceProvider, SourceAggregator, ProviderRegistry, Local/Custom/OpenMedia
│   ├── FanFilm.Search/           # Unified search, deduplication, pagination, history
│   ├── FanFilm.Catalog/          # Movie/TV discovery catalogs, categories, filters, calendar
│   ├── FanFilm.Playback/         # Playback resolution handoff & .strm/.nfo Jellyfin library exporter
│   └── FanFilm.Jellyfin.Plugin/  # Native Jellyfin 12.4 plugin, REST API, metadata/image providers, tasks, HTML5 UI
├── tests/
│   ├── Unit/                     # Core, Search, Catalog, Metadata, Providers, Playback, Config unit tests
│   └── Integration/              # End-to-end API/pipeline tests with mocked HttpMessageHandler
├── test-environment/             # Isolated Docker Compose Jellyfin 12.4 test stack (127.0.0.1 only)
├── scripts/                      # build.sh, test.sh, package.sh, install-linux.sh, install-windows.ps1
├── builds/                       # Generated reproducible plugin ZIPs & release archive
└── docs/                         # Complete audit, architecture, API, security, test & user documentation
```

## Data Flow
```mermaid
flowchart LR
    UI["Jellyfin Web / Android / Android TV<br/>+ FanFilm Explorer Page"] --> API["FanFilmApiController<br/>(/FanFilm/*)"]
    API --> Search["SearchService"]
    API --> Catalog["CatalogService"]
    API --> Playback["PlaybackService & .strm Exporter"]
    Search --> Meta["MetadataService<br/>(TMDb / TVMaze / Trakt)"]
    Catalog --> Meta
    Playback --> Agg["SourceAggregator"]
    Agg --> P1["LocalLibraryProvider"]
    Agg --> P2["CustomFeedProvider (JSON/M3U)"]
    Agg --> P3["OpenMediaCatalogProvider (CC Demo)"]
    Meta --> Cache["CacheService (TTL + Dedup)"]
    Playback --> JF["Jellyfin Native Media Library<br/>& Playback Engine"]
```
