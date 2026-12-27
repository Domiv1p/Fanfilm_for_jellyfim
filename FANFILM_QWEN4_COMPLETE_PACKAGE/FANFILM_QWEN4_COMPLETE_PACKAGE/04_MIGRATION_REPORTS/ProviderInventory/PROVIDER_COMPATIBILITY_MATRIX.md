# Provider Compatibility Matrix (`v2.0.0.0`)

## Active Legal Providers
| Provider | ID | Category | Auth / Key | Live Verified | Capabilities |
|---|---|---|---|---|---|
| **Internet Archive (Public Domain)** | `internet-archive` | `public-domain` | None (keyless public API) | **Yes** (`archive.org`, 22,490+ feature films) | Movie browse, search, MP4/SRT metadata, direct MP4 playback |
| **Local Library / Downloads** | `local-library` | `local` | None | Unit tested | Local movie & `SxxExx` episode scan, sidecar `.srt`/`.vtt` subtitles, Range streaming |
| **Custom Authorized Feed** | `custom-feed` | `custom` | Optional (user feeds) | Unit & integration tested | SSRF-hardened JSON & M3U/M3U8 feed parser, redirect re-validation, byte limit |
| **Open Media Demo Catalog (CC)** | `open-media` | `demo` | None | Unit tested | **Disabled by default** (`EnableDemoCatalog=false`); 4 Blender Foundation CC test films |

## External Metadata Integrations
| Service | Auth / Key | Live Verified | Capabilities |
|---|---|---|---|
| **TVMaze** (`api.tvmaze.com`) | None (keyless) | **Yes** | TV search, show details, cast, seasons, episodes (incl. specials `S00`), daily airing schedule |
| **TMDb v3** (`api.themoviedb.org`) | User API key required | Mocked contract tested | Movies/TV search, trending/popular/top-rated/upcoming, details, credits, artwork, seasons/episodes |
| **Trakt v2** (`api.trakt.tv`) | User Client ID required | Code implemented | Trending/popular/watched/anticipated lists |
| **Fanart.tv** | User API key slot | Config slot only | Optional extra artwork key storage |

## Audited Legacy FanFilm Scrapers (50 total: 19 PL, 31 EN)
All 19 Polish scrapers (`animezone`, `cdahd`, `cdapl`, `cdapremium`, `ekinotv`, `filman`, `filmowo`, `filser`, `hdseans`, `iitv`, `nopremium`, `plex`, `rapideo`, `shinden`, `tb7`, `twojlimit`, `vizjer`, `xt7`, `zaluknijcc`) and 31 English scrapers (`123movies`, `2embed`, `300mbfilms`, `anymovies`, `apimdb`, `bnwmovies`, `cmovieshd`, `filepursuit`, `filmxy`, `fsapi`, `furk`, `gowatchseries`, `hdmovie8`, `imdbbox`, `iwaatch`, `maxrls`, `myflixer`, `myvideolink`, `ororo`, `plockers`, `projectfree`, `putlockersnet`, `rapidmoviez`, `rlsbb`, `scenerls`, `streamlord`, `telepisodes`, `tunemovie`, `ultrahdindir`, `vidsrc`, `watchseriess`) are recorded in [`ProviderRegistry`](../src/FanFilm.Providers/ProviderRegistry.cs) and **NOT migrated as active scrapers** due to unauthorized scraping, paywalls, account-gating, dead domains, or anti-bot/DRM gates (`BLOCKED_LEGAL` / `BLOCKED_TECHNICAL`).
