# Security Policy & Design

## Controls Implemented
- **Zero embedded secrets:** No API keys, tokens, or passwords are embedded in source code. Obfuscated keys discovered in `script.module.ptw/lib/ptw/libraries/apis.py` were intentionally excluded.
- **Secret redaction:** `FanFilmSettings.ToRedactedSummary()` and `RedactSecret()` mask secrets in status/diagnostic endpoints. Config UI uses `type="password"` and `autocomplete="off"`.
- **TLS verification enforced:** `HttpRetryHelper.CreateSafeHttpClient()` uses default .NET certificate validation with no bypass callbacks.
- **URL scheme validation:** `HttpRetryHelper` and `CustomFeedSourceProvider` accept only `http://` and `https://` URLs.
- **Filename sanitization:** `TitleNormalizer.SanitizeFileName()` strips invalid path/filename characters before writing `.strm` and `.nfo` files.
- **XML escaping:** `LibraryExportService` escapes all NFO XML fields via `SecurityElement.Escape()`.
- **No anti-bot / DRM / access-control bypass:** None of the original Cloudflare, CAPTCHA, or JS-unpacking modules were migrated.
- **Authenticated REST API:** All `/FanFilm/*` endpoints require Jellyfin authorization (`[Authorize]`), except `/FanFilm/Status` which returns only non-sensitive redacted health metadata.
- **Isolated test environment:** Docker Compose binds Jellyfin strictly to `127.0.0.1:8096`.
