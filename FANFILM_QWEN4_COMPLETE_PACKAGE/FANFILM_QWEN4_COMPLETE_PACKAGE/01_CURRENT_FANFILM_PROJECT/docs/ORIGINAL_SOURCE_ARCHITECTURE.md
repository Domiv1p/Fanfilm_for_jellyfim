# Original Source Architecture

Analysis based on the authoritative Python 3 continuation (`plugin.video.fanfilm-2023.13.01.0` + `script.module.ptw-2023.13.01.0`) compared against the original baseline (`mrknow/filmkodi` `plugin.video.fanfilm-2017.04.05.1`).

## Entry Points (`plugin.video.fanfilm-2023.13.01.0`)
| File | Role | Kodi Dependency |
|---|---|---|
| `default.py` | Central action router dispatching 91 query-string actions (`?action=...`) | `sys.argv`, `xbmcplugin`, `xbmcgui` |
| `service.py` | Startup background daemon: version logging, periodic Trakt/TMDb/IMDb library sync timers, cache cleanup timer | `xbmc.executeJSONRPC`, `RunPlugin()` |
| `epg.py` | EPG search launcher mapping TV Guide `ListItem` title/year/episode to FanFilm search actions | `xbmc.getInfoLabel`, `ActivateWindow` |
| `checker.py` / `test.py` | Developer/diagnostic helper scripts | Kodi environment |

## Indexers (`resources/lib/indexers/`)
- `navigator.py` (21 methods): Root menu tree (`movies`, `mymovies`, `tvshows`, `mytvshows`, `tools`, `library`, `downloads`, `search`, `views`, cache management, info check).
- `movies.py` (27 methods): TMDb/Trakt/IMDb catalog browsing, genres, languages, certifications, years, top years, awards, similar movies, companies, persons, search/history/EPG search, user lists.
- `tvshows.py` (25 methods): TMDb/Trakt/IMDb TV discovery, networks, genres, languages, certifications, years, top years, persons, search/history, user lists.
- `episodes.py` (23 methods): Season listings, episode listings, calendar/upcoming episodes, Trakt progress/widgets, TVMaze & Fanart.tv artwork enrichment.
- `channels.py` (1 method): Channel-based catalog lookup.
- `super_info.py`: Consolidated metadata helper.
- `justwatch/` & `jwgraph/`: JustWatch GraphQL API client for streaming availability lookup (with vendored `gql` and `backoff`).

## Core Shared Library (`script.module.ptw-2023.13.01.0/lib/ptw/libraries/`)
- **HTTP & Caching:** `client.py`, `cache.py`, `cachemeta.py`, `metacache.py`, `keepalive.py`, `proxy.py`, `workers.py`
- **Metadata & Lists:** `tmdbauth.py`, `trakt.py`, `trakt_api2.py`, `tvmaze.py`, `anilist.py`, `thexem.py`, `apis.py` (obfuscated embedded keys — excluded!)
- **Title / Date / Genre Normalization:** `cleantitle.py`, `cleandate.py`, `cleangenre.py`, `regex.py`, `PTN/` (parse-torrent-name)
- **Source Aggregation & Quality:** `sources.py`, `source_utils.py`, `more_sources.py`, `get_source_info.py`, `videoquality.py`, `directstream.py`
- **User State:** `bookmarks.py`, `favourites.py`, `playcount.py`, `playcount_cp.py`, `search.py`
- **Playback & Downloads:** `player.py`, `downloader.py`, `simpledownloader.py`, `subtitles.py`, `trailer.py`, `selectdialog.py`
- **Kodi Glue & UI:** `control.py`, `gui_utils.py`, `views.py`, `addon_utils.py`, `captcha.py`, `changelog.py`, `log_utils.py`, `loguploader.py`
- **Library Generation:** `libtools.py` (generates `.strm` files for Kodi library import)
- **Anti-bot / Obfuscation Helpers (NOT migrated):** `cloudflare.py`, `cfdecoder.py`, `cfscrape/`, `jsunpack.py`, `jsunfuck.py`, `unjuice.py`, `unwise.py`

## Source Providers (`resources/lib/sources/`)
- **Polish (`pl/`, 21 modules):** `animezone`, `cdahd`, `cdapl`, `cdapremium`, `ekinotv`, `external`, `filman`, `filmowo`, `filser`, `hdseans`, `iitv`, `nopremium`, `plex`, `pobrane`, `rapideo`, `shinden`, `tb7`, `twojlimit`, `vizjer`, `xt7`, `zaluknijcc`.
- **English (`en/`, 32 modules):** `123movies`, `2embed`, `300mbfilms`, `anymovies`, `apimdb`, `bnwmovies`, `cmovieshd`, `filepursuit`, `filmxy`, `fsapi`, `furk`, `gowatchseries`, `hdmovie8`, `imdbbox`, `iwaatch`, `library`, `maxrls`, `myflixer`, `myvideolink`, `ororo`, `plockers`, `projectfree`, `putlockersnet`, `rapidmoviez`, `rlsbb`, `scenerls`, `streamlord`, `telepisodes`, `tunemovie`, `ultrahdindir`, `vidsrc`, `watchseriess`.
- **Baseline 2017 (`mrknow/filmkodi`):** 8 active scrapers + 16 disabled scrapers + bundled `f4mproxy` and legacy `resolvers/`.

## Configuration
- `resources/settings.xml`: 9 categories, 203 setting IDs covering general display, movie/TV catalogs, source search/filtering/sorting, PL provider toggles/credentials, EN provider toggles/credentials, subtitles, downloads/library paths, accounts/API keys/auth (TMDb, Trakt, Debrid, Plex, Furk, Ororo), and maintenance/cache scheduling.
