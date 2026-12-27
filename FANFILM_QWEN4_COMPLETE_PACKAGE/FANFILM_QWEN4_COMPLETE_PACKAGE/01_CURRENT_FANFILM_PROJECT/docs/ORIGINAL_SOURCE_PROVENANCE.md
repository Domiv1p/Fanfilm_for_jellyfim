# Original Source Provenance

## Sources Acquired and Preserved Unchanged

All original source code is preserved untouched under `original-fanfilm/` in the project workspace.

### 1. Primary Starting Point — `mrknow/filmkodi`
- **URL:** `https://github.com/mrknow/filmkodi`
- **Local path:** `original-fanfilm/filmkodi/`
- **Git history:** Cloned in full (`master` HEAD `0162cde`, tag `2018.06.20.1`).
- **Branches:** `master`, `origin/telewizjada_i_wizja`.
- **Add-on version inside repo:** `plugin.video.fanfilm` `2017.04.05.1` (Python 2 / Kodi 17 era, alpha).
- **File count in `plugin.video.fanfilm`:** 243 files.
- **Repository-level license:** Apache-2.0 (`LICENSE`).
- **Add-on-level license:** **GPL-3.0** (`plugin.video.fanfilm/LICENSE.txt` and `README.md`).
- **Key finding:** This repo is archived/inactive since 2018-06-24 and represents an early alpha of FanFilm for Python 2.

### 2. Authoritative Modern Continuation — `fanfilm/repository.fanfilm`
- **URL:** `https://github.com/fanfilm/repository.fanfilm`
- **Local path:** `original-fanfilm/zips19/` (downloaded archives) and `original-fanfilm/fanfilm-latest/` (extracted untouched).
- **Latest commit:** `ac9d1e5` (2026-04-03).
- **Packages acquired:**
  - `plugin.video.fanfilm-2023.13.01.0.zip` (1,355,223 bytes) — Kodi 19+/20 Python 3 edition.
  - `script.module.ptw-2023.13.01.0.zip` (419,534 bytes) — Core shared Python 3 library used by FanFilm (`control`, `sources`, `metacache`, `trakt`, `tmdbauth`, `playcount`, `bookmarks`, `subtitles`, `workers`, etc.).
- **Repository license:** **GPL-3.0** (`LICENSE`).
- **Related packages present in `zips19/` (not extracted):** `script.fanfilm.metadata` (9 MB), `script.module.js2py`, `script.module.metahandler`, `script.module.pyjsparser`.

## Licensing Compliance Note
Because `plugin.video.fanfilm` in **both** `mrknow/filmkodi` and `fanfilm/repository.fanfilm` is licensed under **GPL-3.0** (and Jellyfin itself is GPL-2.0 / plugin template is GPL-3.0), this new C# implementation:
- Is licensed under **GPL-3.0**.
- Preserves attribution to the original FanFilm / MrKnow / PTW authors for architectural design and feature definitions.
- **Does NOT copy** obfuscated API keys from `script.module.ptw/lib/ptw/libraries/apis.py`.
- **Does NOT include** Kodi runtime libraries (`xbmc*`), unlicensed third-party vendored binaries, or unauthorized scraping/DRM bypass code.
