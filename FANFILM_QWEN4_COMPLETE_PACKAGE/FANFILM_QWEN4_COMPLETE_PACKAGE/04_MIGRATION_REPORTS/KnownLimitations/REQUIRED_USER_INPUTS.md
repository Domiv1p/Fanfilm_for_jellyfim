# Required User Inputs

This project is designed to build, test, and package **without any manual intervention**. Development and automated testing do not require user credentials, personal computers, or pre-installed Jellyfin servers.

## Optional Runtime Configuration (Supplied by User After Installation)

Because private API keys and account credentials are **never embedded in source code**, the user should enter their own credentials in the Jellyfin Dashboard → Plugins → **FanFilm for Jellyfin** settings page after installing the plugin:

| Setting | Required? | Purpose |
|---|---|---|
| **TMDb API Key** | Recommended | Live movie/TV catalog discovery, search, artwork, cast/crew, genres, years, certifications, and user lists via The Movie Database (v3 API). |
| **Trakt Client ID & Secret** | Optional | Trakt trending/popular/calendar lists, collection sync, watch progress, and scrobbling. |
| **Fanart.tv API Key** | Optional | Extra clearart/logo/banner artwork enrichment. |
| **OpenSubtitles / Subtitle Provider Credentials** | Optional | External subtitle lookup if desired alongside Jellyfin's built-in subtitle providers. |
| **Custom Authorized Media / Catalog Endpoints** | Optional | User-configured HTTP/HLS/M3U or self-hosted authorized source providers. |

## Decisions Not Requiring User Input
- Target server version: Jellyfin **12.4** (latest stable, `net10.0`).
- Architecture: **Full C# / .NET 10 modular solution** (zero Kodi dependency, zero separate runtime required for the plugin itself).
- Packaging: Reproducible Jellyfin plugin ZIP + complete source/docs release archive + Docker Compose test environment.
