# Frontend Integration

## Preserving the Native Jellyfin Look & Feel
1. **Settings Page (`configPage.html`):** Registered via `IHasWebPages` using Jellyfin's native `emby-input`, `emby-select`, `emby-checkbox`, and `emby-button` components so it inherits the stock Jellyfin dark theme automatically.
2. **FanFilm Explorer (`explorerPage.html`):** Registered with `EnableInMainMenu = true` in the Jellyfin Dashboard menu, providing search, catalog browsing (`Open Media (CC)`, `Trending`), and authorized source discovery matching Jellyfin's dark palette.
3. **Native Multi-Client Experience (`.strm` + `.nfo`):** Stock Jellyfin clients (Android TV, Android phone, iOS, Tablets, Desktop) cannot load arbitrary plugin JS. Exporting discovered authorized media into a standard Jellyfin library folder gives 100% native cards, details pages, search, and playback controls on every device.
