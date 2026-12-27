# Playback Architecture

## End-to-End Playback Flow (Zero Kodi Dependency)
1. User discovers a movie or series via **FanFilm Explorer** (Dashboard) or `/FanFilm/Search` / `/FanFilm/Catalog`.
2. User queries authorized sources via `/FanFilm/Sources?title=...&mediaType=...&year=...`.
3. `SourceAggregator` fans out in parallel across enabled providers (`OpenMediaCatalogProvider`, `LocalLibrarySourceProvider`, `CustomFeedSourceProvider`), applying per-provider timeouts, error isolation, minimum quality filters, and language/quality ranking.
4. User selects a source:
   - **Direct Preview / Resolve:** `POST /FanFilm/Playback/Resolve/{sourceId}` returns a `PlaybackResolution` descriptor (`ResolvedUrl`, `StreamType`, `Container`, `MimeType`, `SupportsDirectPlay`, `Subtitles`).
   - **Native Jellyfin Library Playback (Recommended for Android TV / Mobile / Web):** `POST /FanFilm/Library/ExportMovie` (or `LibraryExportService.ExportEpisode`) writes standard **`.strm` + `.nfo`** files into the user's configured Jellyfin library folder. Jellyfin indexes them as native Movies/Series/Episodes with full posters, progress tracking, subtitles, direct play, and transcoding across **every Jellyfin client**.

## Client-Specific Behavior
- **Desktop Web Browser:** Full Explorer UI + direct preview + native `.strm` playback.
- **Android / Android TV / Tablets:** Native `.strm` library entries provide full Jellyfin remote-control, poster grid, details page, and native ExoPlayer/MPV playback without needing any custom client build.

## Explicitly Excluded
- Kodi resolver/player bridge.
- DRM circumvention or unauthorized access.
