# Third-Party Services

| Service | Usage | Auth Required | Keyless Fallback | Terms Note |
|---|---|---|---|---|
| **TMDb v3 API** (`api.themoviedb.org`) | Movie/TV search, discovery catalogs, details, seasons, episodes, artwork | Yes (user API key) | Falls back to TVMaze (TV) / Open Media (movies) | Users must obtain their own free personal API key and follow TMDb attribution rules. |
| **TVMaze API** (`api.tvmaze.com`) | Public TV show search & episode metadata | **No** (public keyless API) | Built-in | Free public API; rate limits respected via TTL cache & 429 backoff. |
| **Trakt API v2** (`api.trakt.tv`) | Trending, popular, watched, anticipated lists | Yes (user Client ID) | Optional | Users supply their own Trakt Client ID. |
| **Fanart.tv** | Configuration slot for extra artwork enrichment | Yes (user API key) | Optional | Not embedded; user-supplied only. |
| **Custom JSON/M3U Feeds** | User-authorized HTTP/HLS media stream lists | Optional | Disabled until URL configured | User is responsible for ensuring authorization of any configured feed. |
