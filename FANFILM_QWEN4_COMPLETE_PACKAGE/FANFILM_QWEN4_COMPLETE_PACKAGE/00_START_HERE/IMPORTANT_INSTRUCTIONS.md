# Important Instructions for Qwen 4

1. **This package is a read-only snapshot** of `FanFilm-for-Jellyfin` at commit `db6326d` (`v4.0.0.0`).
2. **Verify everything independently:** Re-run `./scripts/build.sh` and `./scripts/test.sh` before making changes, and audit code directly rather than trusting markdown summaries.
3. **Preserve prior releases:** Do not overwrite `v1.0.0.0`, `v2.0.0.0`, `v3.0.0.0`, `v3.1.0.0`, or `v4.0.0.0` artifacts in `03_PREVIOUS_RELEASES/`.
4. **Respect security & legal boundaries:**
   - Never add DRM, paywall, CAPTCHA, or anti-bot bypass code.
   - Never embed real API keys, tokens, or passwords in source code.
   - Preserve `UrlSecurityValidator` SSRF protections on all outbound URL fetches and redirects.
   - Keep `EnableDemoCatalog = false` by default in production.
5. **Jellyfin 12.4 specifics:**
   - Use `Authorization: MediaBrowser Client=..., Device=..., DeviceId=..., Version=..., Token=...` (not legacy `X-Emby-Authorization`).
   - Mount the plugin directory **writable** in Docker so Jellyfin can write `meta.json`.
   - Wait for `/health` body `Healthy` (not merely HTTP 200, because Jellyfin returns HTTP 200 `Degraded` during initialization).
6. **Git history:** Use `git clone 01_CURRENT_FANFILM_PROJECT/git-history/fanfilm-for-jellyfin.bundle` to recreate the full Git repository with all branches and baseline tags.
