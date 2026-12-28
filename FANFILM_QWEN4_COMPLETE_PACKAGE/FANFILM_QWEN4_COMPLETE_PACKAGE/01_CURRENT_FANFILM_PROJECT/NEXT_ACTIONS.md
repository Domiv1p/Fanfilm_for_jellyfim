# Next Actions (Post-V5.1)

1. **Visual browser UI check** — open `FanFilm Explorer` in a desktop browser and on Android TV (see `docs/ANDROID_TV_COMPATIBILITY.md`). Not yet done in this environment.
2. **Live Jellyfin 12.4 Docker E2E** — re-run the authenticated Docker verification against V5.1 (the 13-endpoint run predates the DI fixes; procedure documented in `FANFILM_V5.1_COMPLETION_REPORT.md` §10).
3. **Add a personal TMDb v3 API key** (and optional Trakt Client ID) in **Dashboard → Plugins → FanFilm for Jellyfin** to unlock live TMDb/Trakt discovery catalogs.
4. **Configure `StrmExportPath`** and add it as a Jellyfin library for native `.strm` playback on Android TV / mobile.
5. **Android/Android TV device test** — no device/emulator available in this environment.
6. Optionally add further legal public-domain/authorized `ISourceProvider` adapters (320 `BLOCKED_LEGAL` inventory entries remain candidates).
