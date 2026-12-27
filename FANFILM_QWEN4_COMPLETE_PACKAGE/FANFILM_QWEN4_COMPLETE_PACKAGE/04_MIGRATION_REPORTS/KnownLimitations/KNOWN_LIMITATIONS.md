# Known Limitations (`v2.0.0.0`)

1. **Legacy Third-Party Scrapers (50 total):** 19 Polish and 31 English scrapers from original FanFilm are NOT migrated as active scrapers due to unauthorized scraping, paywalls, account-gating, dead domains, or anti-bot/DRM protection.
2. **External API Keys Not Embedded:** TMDb trending/popular/top-rated/upcoming catalogs and Trakt lists require the user to supply their own API keys in plugin settings. When absent, the plugin honestly returns `source: "missing-api-key"` with a clear `StatusMessage`. (Keyless **Internet Archive** public-domain movies and **TVMaze** TV search/seasons/episodes/schedule work out of the box.)
3. **Android / Android TV Native UI:** No Android emulator or physical device is present in this headless Linux VM, so native Android/Android TV client testing is honestly marked **NOT TESTED** with a manual verification guide in [`ANDROID_TV_COMPATIBILITY.md`](ANDROID_TV_COMPATIBILITY.md).
4. **JustWatch GraphQL & IMDb HTML Scraping:** Excluded (undocumented private GraphQL / ToS-restricted scraping).
5. **Stream Relay Scope:** `GET /FanFilm/Stream/{sourceId}` supports full HTTP Range streaming (`enableRangeProcessing: true`) for authorized local files and SSRF-validated HTTP redirects for public HTTPS/HTTP media URLs; it does not decrypt DRM or proxy unauthorized services.
