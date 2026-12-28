# FanFilm for Jellyfin REST API Reference (`v4.0.0.0`)

All endpoints except `/FanFilm/Status` and `/FanFilm/Coverage` require Jellyfin authentication:
```text
Authorization: MediaBrowser Client="MyClient", Device="Dev", DeviceId="dev-1", Version="4.0.0", Token="<ACCESS_TOKEN>"
```

| Method | Route | Auth | Description |
|---|---|---|---|
| `GET` | `/FanFilm/Status` | Anonymous | Plugin version, active/registered counts, redacted config, canonical summary |
| `GET` | `/FanFilm/Coverage` | Anonymous | Live 419-entry canonical status & category breakdown |
| `GET` | `/FanFilm/Inventory` | Required | Filterable list of all 419 canonical entries (`?status=&category=`) |
| `GET` | `/FanFilm/Categories` | Required | Movie & TV catalog categories (`?mediaType=Movie\|Series`) |
| `GET` | `/FanFilm/Catalog/{categoryId}` | Required | `public_domain`, `airing_today`, `trending`, `popular`, `top_rated`, `now_playing`, `upcoming`, `demo` |
| `GET` | `/FanFilm/Search` | Required | Unified search (`?query=&mediaType=&year=&page=&recordHistory=true`) |
| `GET` | `/FanFilm/Search/History` | Required | Per-user search history |
| `DELETE` | `/FanFilm/Search/History/{id}` | Required | Delete one history entry |
| `DELETE` | `/FanFilm/Search/History` | Required | Clear current user's history |
| `GET` | `/FanFilm/Details/{mediaType}/{id}` | Required | Movie/series details |
| `GET` | `/FanFilm/Series/{id}/Seasons` | Required | Seasons list (TVMaze or TMDb) |
| `GET` | `/FanFilm/Series/{id}/Seasons/{seasonNumber}/Episodes` | Required | Episodes list (incl. `Season 0` specials) |
| `GET` | `/FanFilm/Anime` | Required | Keyless AniList GraphQL anime search |
| `GET` | `/FanFilm/Anime/Trending` | Required | Keyless AniList trending anime |
| `GET` | `/FanFilm/OEmbed?url=...` | Required | Official keyless Vimeo/Dailymotion/YouTube oEmbed metadata |
| `GET` | `/FanFilm/Url/Classify?url=...` | Required | Lawful URL classification (`MediaHostClassifier`) |
| `GET` | `/FanFilm/Providers?includeLegacy=true` | Required | Active providers + legacy audit descriptors |
| `GET` | `/FanFilm/Providers/Health` | Required | Live provider health reports |
| `GET` | `/FanFilm/Diagnostics` | Required | Validation, cache stats, redacted config, provider health |
| `POST` | `/FanFilm/Connections/Test` | Required | Live connectivity & auth test for TVMaze, AniList, Internet Archive, TMDb, Trakt, OpenSubtitles |
| `GET` | `/FanFilm/Sources` | Required | Parallel source aggregation (`?title=&mediaType=&year=&season=&episode=`) |
| `POST` | `/FanFilm/Playback/Resolve/{sourceId}` | Required | Resolve cached source ID to `PlaybackResolution` |
| `GET` | `/FanFilm/Stream/{sourceId}` | Required | Range-capable `PhysicalFile` for local files; SSRF-checked redirect for public HTTP(S) |
| `POST` | `/FanFilm/Library/ExportMovie` | Required | Export movie `.strm` + `.nfo` |
| `POST` | `/FanFilm/Library/ExportEpisode` | Required | Export episode `.strm` + `tvshow.nfo` + episode `.nfo` |
| `GET` | `/FanFilm/Favorites` | Required | Per-user favorites |
| `POST` | `/FanFilm/Favorites` | Required | Add/update favorite |
| `DELETE` | `/FanFilm/Favorites/{id}` | Required | Remove favorite |
| `POST` | `/FanFilm/Cache/Clear` | Required | Clear all or prefix-matched cache entries |
