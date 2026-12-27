# FanFilm v4.0 Known Limitations

1. **Remaining `BLOCKED_LEGAL` entries (`257` of `420`):** Third-party unauthorized streaming scrapers, hoster resolvers, anti-bot/CAPTCHA/JS-obfuscation modules, and obfuscated embedded private API keys (`apis.py`). These are intentionally NOT migrated.
2. **Duplicate & Obsolete entries explicitly separated:** `49` `DUPLICATE_ALIAS` resolver entries (cross-linked to canonical 2017 siblings) and `21` `OBSOLETE` entries (already disabled in original source or permanently shut down by Google).
3. **Credentialed Services (`21` `NEEDS_AUTHENTICATION`, `7` `NEEDS_USER_CONFIGURATION`):** TMDb, Trakt, OpenSubtitles, Twitch, Google Drive/Photos, and paid debrid services require user-supplied API keys or accounts. Keyless **Internet Archive**, **TVMaze**, **AniList**, **TheXEM**, **Vimeo oEmbed**, and **Dailymotion oEmbed** work out of the box.
4. **Native Android / Android TV testing:** Not tested in this headless Linux VM (no emulator/device). Supported workflow is `.strm` + `.nfo` library export (see `docs/ANDROID_TV_COMPATIBILITY.md`).
5. **Visual Browser Verification:** Headless VM has no interactive browser attached to the authenticated Jellyfin web client.
