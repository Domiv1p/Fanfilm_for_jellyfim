# Excluded Files & Security Redactions

The following items were **intentionally excluded** from `FANFILM_QWEN4_COMPLETE_PACKAGE.zip` while leaving the original repository at `/home/antigravity/FanFilm-for-Jellyfin` completely untouched:

| Path / Pattern | Reason |
|---|---|
| `02_ORIGINAL_FANFILM_SOURCES/script.module.ptw/script.module.ptw-2023.13.01.0/lib/ptw/libraries/apis.py` | **Security policy:** Upstream legacy Python module contains obfuscated embedded private API keys. Excluded from the handoff archive (values intentionally not printed). Original file remains untouched in the local workspace. |
| `**/bin/`, `**/obj/`, `**/.vs/` | Reproducible .NET build artifacts excluded to reduce archive weight; regenerate with `./scripts/build.sh`. |
| `**/__pycache__/`, `**/*.pyc`, `**/*.pyo` | Python bytecode caches. |
| `test-environment/config/`, `test-environment/cache/`, `test-environment/media/` | Runtime Jellyfin Docker state (includes container-generated `device.txt`, SQLite DB, logs, and local test config). Not needed to reproduce tests. |
| `01_CURRENT_FANFILM_PROJECT/original-fanfilm/` | Not duplicated inside `01_`; complete original source trees live in `02_ORIGINAL_FANFILM_SOURCES/`. |
| `01_CURRENT_FANFILM_PROJECT/builds/`, `01_CURRENT_FANFILM_PROJECT/backups/` | Not duplicated inside `01_`; all 5 preserved release versions (`v1`–`v4`) live in `03_PREVIOUS_RELEASES/`. |
| `01_CURRENT_FANFILM_PROJECT/.git/` | Replaced by the portable, self-contained Git bundle `01_CURRENT_FANFILM_PROJECT/git-history/fanfilm-for-jellyfin.bundle` (plus `git-log-full.txt`, `git-tags.txt`, `git-branches.txt`) to avoid embedded-repo warnings while preserving 100% of commit history, branches, and tags. |
