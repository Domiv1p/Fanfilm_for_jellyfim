# Migration Compatibility Matrix

## Provider & Scraper Compatibility Summary

Every scraper from `plugin.video.fanfilm-2023.13.01.0` (`resources/lib/sources/pl/` and `resources/lib/sources/en/`) was audited.

| Category | Count | Decision | Reason |
|---|---:|---|---|
| Local / Library / Downloaded (`library`, `pobrane`) | 2 | **MIGRATED** | Authorized local files owned by the user |
| External / Custom Feed (`external` concept) | 1 | **MIGRATED** | Replaced by configurable JSON/M3U authorized stream feed provider |
| Open-Media Verification Provider (new) | 1 | **ADDED** | Legitimate public test media (Blender Foundation Creative Commons) for end-to-end validation |
| Polish third-party scrapers (`animezone`, `cdahd`, `cdapl`, `cdapremium`, `ekinotv`, `filman`, `filmowo`, `filser`, `hdseans`, `iitv`, `nopremium`, `plex`, `rapideo`, `shinden`, `tb7`, `twojlimit`, `vizjer`, `xt7`, `zaluknijcc`) | 19 | **NOT MIGRATED** (cataloged in registry) | Unauthorized scraping, anti-bot/Cloudflare gates, paywalls, or account-gated private services (note: Plex users already connect directly or use native media folders) |
| English third-party scrapers (`123movies`, `2embed`, `300mbfilms`, `anymovies`, `apimdb`, `bnwmovies`, `cmovieshd`, `filepursuit`, `filmxy`, `fsapi`, `furk`, `gowatchseries`, `hdmovie8`, `imdbbox`, `iwaatch`, `maxrls`, `myflixer`, `myvideolink`, `ororo`, `plockers`, `projectfree`, `putlockersnet`, `rapidmoviez`, `rlsbb`, `scenerls`, `streamlord`, `telepisodes`, `tunemovie`, `ultrahdindir`, `vidsrc`, `watchseriess`) | 31 | **NOT MIGRATED** (cataloged in registry) | Unauthorized scraping, dead domains, paywalls, or anti-bot/DRM gates |

### Legal & Technical Principle
The **FanFilm provider abstraction** (`ISourceProvider` + `SourceAggregator` + `ProviderRegistry`) preserves the full discovery, quality/language scoring, timeout, caching, and error-isolation design of original FanFilm. Any legitimate future provider plugin or user-owned authorized feed can be registered without modifying core code. No DRM bypass, CAPTCHA bypass, Cloudflare bypass, or unauthorized scraping is included.
