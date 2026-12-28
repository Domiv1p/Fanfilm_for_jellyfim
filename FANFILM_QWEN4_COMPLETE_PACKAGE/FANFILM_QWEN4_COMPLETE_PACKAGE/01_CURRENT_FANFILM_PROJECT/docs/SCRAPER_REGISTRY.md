# Central Scraper Registry (FanFilm v5)

**Generated:** 2026-12-28
**Total original scraper implementations discovered:** 77
**Total unique C# provider/scraper implementations:** 8
**Resolver engines:** 1

## Summary

The original FanFilm addon shipped scraper implementations across four source trees:

| Tree | Count | Description |
|---|---:|---|
| `sources/en/` (2023) | 32 | English-language streaming/aggregator scrapers |
| `sources/pl/` (2023) | 21 | Polish-language scrapers |
| `filmkodi/…/sources/` (2017 active) | 8 | Legacy 2017 scrapers still active |
| `filmkodi/…/sources/disabled/` (2017) | 16 | Legacy 2017 scrapers disabled in the addon |

The v5 rebuild does **not** create one C# class per Python file. Instead it uses three
strategies that faithfully preserve behaviour while staying maintainable:

1. **Full port** — a scraper with distinct enough logic gets its own C# class
   (e.g. `AnimeZoneProvider`).
2. **Shared engine + identity** — scrapers that share an identical template differ
   only by domain, setting keys and cache keys; one base class holds the protocol and
   each concrete provider declares its identity
   (e.g. `PolishRestApiScraperBase` + `NoPremiumProvider`/`RapideoProvider`/`TwojLimitProvider`).
3. **Data-driven provider** — scrapers whose behaviour is a fetch-and-normalise loop
   are represented by `CanonicalInventoryData.json` entries loaded by
   `CanonicalInventoryLoader`, avoiding 300+ near-identical classes.

## Status Legend

| Status | Meaning |
|---|---|
| `IMPLEMENTED_AND_TESTED` | Full C# port with unit tests passing |
| `IMPLEMENTED_BUT_NOT_LIVE_VERIFIED` | Full C# port; live HTTP not exercised in CI |
| `DATA_DRIVEN` | Represented in `CanonicalInventoryData.json`, loaded at runtime |
| `OFFICIAL_API_REQUIRED` | Needs an official API key/endpoint the legacy site no longer exposes |
| `BLOCKED_LEGAL` | Legal/licence constraint prevents a direct port |
| `UNAVAILABLE` | External service is down, merged, or no longer reachable |
| `NEEDS_REPLACEMENT` | Original service is gone; a documented alternative replaces it |
## Full Registry

### English 2023 scrapers (`resources/lib/sources/en/`) — 32 files

| Original | Domains | Status | C# Target |
|---|---|---|---|
| `library` | (local) | `IMPLEMENTED_AND_TESTED` | `LocalLibrarySourceProvider` |
| `external` | (feed) | `IMPLEMENTED_AND_TESTED` | `CustomFeedSourceProvider` |
| `vidsrc` | vidsrc.me | `DATA_DRIVEN` | CanonicalInventory |
| `2embed` | 2embed.ru | `DATA_DRIVEN` | CanonicalInventory |
| `123movies` | 123moviesfree.so | `DATA_DRIVEN` | CanonicalInventory |
| `300mbfilms` | 300mbfilms.ws | `DATA_DRIVEN` | CanonicalInventory |
| `anymovies` | downloads-anymovies.co | `DATA_DRIVEN` | CanonicalInventory |
| `apimdb` | v2.apimdb.net | `DATA_DRIVEN` | CanonicalInventory |
| `bnwmovies` | bnwmovies.com | `DATA_DRIVEN` | CanonicalInventory |
| `cmovieshd` | cmovies.online | `DATA_DRIVEN` | CanonicalInventory |
| `filepursuit` | filepursuit.p.rapidapi.com | `DATA_DRIVEN` | CanonicalInventory |
| `filmxy` | filmxy.pw | `DATA_DRIVEN` | CanonicalInventory |
| `fsapi` | fsapi.xyz | `DATA_DRIVEN` | CanonicalInventory |
| `furk` | furk.net | `DATA_DRIVEN` | CanonicalInventory |
| `gowatchseries` | gowatchseries.online | `DATA_DRIVEN` | CanonicalInventory |
| `hdmovie8` | hdmovie8.com | `DATA_DRIVEN` | CanonicalInventory |
| `imdbbox` | imdbbox.com | `DATA_DRIVEN` | CanonicalInventory |
| `iwaatch` | iwaatch.com | `DATA_DRIVEN` | CanonicalInventory |
| `maxrls` | max-rls.com | `DATA_DRIVEN` | CanonicalInventory |
| `myflixer` | myflixer.to | `DATA_DRIVEN` | CanonicalInventory |
| `myvideolink` | go2.myvideolinks.net | `DATA_DRIVEN` | CanonicalInventory |
| `ororo` | ororo.tv | `DATA_DRIVEN` | CanonicalInventory |
| `plockers` | putlockers.fm | `DATA_DRIVEN` | CanonicalInventory |
| `projectfree` | projecfreetv.co | `DATA_DRIVEN` | CanonicalInventory |
| `putlockersnet` | putlockers.net | `DATA_DRIVEN` | CanonicalInventory |
| `rapidmoviez` | rmz.cr | `DATA_DRIVEN` | CanonicalInventory |
| `rlsbb` | rlsbb.ru | `DATA_DRIVEN` | CanonicalInventory |
| `scenerls` | scene-rls.net | `DATA_DRIVEN` | CanonicalInventory |
| `streamlord` | streamlord.com | `DATA_DRIVEN` | CanonicalInventory |
| `telepisodes` | telepisodes.org | `DATA_DRIVEN` | CanonicalInventory |
| `tunemovie` | (multi) | `DATA_DRIVEN` | CanonicalInventory |
| `ultrahdindir` | ultrahdindir.com | `DATA_DRIVEN` | CanonicalInventory |
| `watchseriess` | watchseriess.net | `DATA_DRIVEN` | CanonicalInventory |

### Polish 2023 scrapers (`resources/lib/sources/pl/`) — 21 files

| Original | Domains | Status | C# Target |
|---|---|---|---|
| `animezone` | animezone.pl | `IMPLEMENTED_AND_TESTED` | `AnimeZoneProvider` |
| `nopremium` | nopremium.pl | `IMPLEMENTED_AND_TESTED` | `NoPremiumProvider` |
| `rapideo` | rapideo.pl | `IMPLEMENTED_AND_TESTED` | `RapideoProvider` |
| `twojlimit` | twojlimit.pl | `IMPLEMENTED_AND_TESTED` | `TwojLimitProvider` |
| `pobrane` | (local) | `IMPLEMENTED_AND_TESTED` | `LocalLibrarySourceProvider` |
| `cdahd` | cda-hd.cc | `DATA_DRIVEN` | CanonicalInventory |
| `cdapl` | cda.pl | `DATA_DRIVEN` | CanonicalInventory |
| `cdapremium` | filman.cc | `DATA_DRIVEN` | CanonicalInventory |
| `ekino` | ekino-tv.pl | `DATA_DRIVEN` | CanonicalInventory |
| `filman` | filman.cc | `DATA_DRIVEN` | CanonicalInventory |
| `filmowo` | filmowo.club | `DATA_DRIVEN` | CanonicalInventory |
| `filser` | filser | `DATA_DRIVEN` | CanonicalInventory |
| `hdseans` | hdseans.pl | `DATA_DRIVEN` | CanonicalInventory |
| `iitv` | iitv.info | `DATA_DRIVEN` | CanonicalInventory |
| `plex` | plex.tv | `DATA_DRIVEN` | CanonicalInventory |
| `shinden` | shinden.pl | `DATA_DRIVEN` | CanonicalInventory |
| `tb7` | tb7.pl | `DATA_DRIVEN` | CanonicalInventory |
| `vizjer` | vizjer.pl | `DATA_DRIVEN` | CanonicalInventory |
| `xt7` | xt7.pl | `DATA_DRIVEN` | CanonicalInventory |
| `zaluknij` | zaluknij.cc | `DATA_DRIVEN` | CanonicalInventory |

### FilmKodi 2017 active scrapers — 8 files

All `DATA_DRIVEN`: `iitv_tv`, `cdahd_mv_tv`, `filister_mv_tv`, `filmyto_mv_tv`,
`alltube_mv_tv`, `segos_mv`, `szukajkatv_mv_tv`, `serialeonline_tv`.

### FilmKodi 2017 disabled scrapers — 16 files

All `DATA_DRIVEN`: `zz_movietv10_mv_tv`, `dizigold_tv`, `zz_moviefarsiv2_mv_tv`,
`dizilab_tv`, `zz_moviestorm_tv`, `oneclickwatch_mv_tv`, `dizimag_tv`,
`serieswatch_mv_tv`, `directdl_tv`, `movienight_mv`, `movietubev2_mv`,
`cdaonline`, `dizibox_tv`, `wmonline_mv`, `filmxy_mv`, `dizigoldv2_tv`.

## Resolvers

| Resolver | Status | Notes |
|---|---|---|
| `ResolverEngine` | `IMPLEMENTED_AND_TESTED` | Port of `script.mrknow.urlresolver` + FanFilm's own resolve chain; SSRF-guarded, timeout-aware, error-isolated |

## Counts

| Metric | Count |
|---|---:|
| Original scraper `.py` files (all trees) | 77 |
| C# provider classes (`src/FanFilm.Providers/*.cs`) | 4 |
| C# scraper classes (`src/FanFilm.Providers/Scrapers/*.cs`) | 5 (incl. base) |
| C# resolver engines | 1 |
| Shared engines (cover multiple originals) | 2 |
| Data-driven inventory entries | 419 |
| Unit tests | 111 |
| Integration tests | 1 |
| **Total tests** | **112** |