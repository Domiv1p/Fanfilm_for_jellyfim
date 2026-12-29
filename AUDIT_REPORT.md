# FanFilm V5 — Independent Release Audit

**Auditor:** OpenHands (independent pass)
**Date:** 2026-12-28
**Repository:** `Domiv1p/FanFilm_for_jellyfim`
**Branch audited:** `feature/fanfilm-v5-rebuild` @ `4125d66`
**Scope:** Full independent re-verification of every claim in `V5_COMPLETION_REPORT.md`, the release zip, the repo structure, and the build/test pipeline. No files were modified, rewritten, or deleted.

---

## 1. Method

Every claim was re-derived from the actual file system and git objects — not from other documents:

- `dotnet build -c Release` and `dotnet test` re-executed from a clean `obj/` state.
- Source files counted, grepped, and hash-checked directly.
- `FANFILM_V5_RELEASE.zip` opened and compared byte-for-byte against the repo tree.
- `07_PACKAGE_INTEGRITY/SHA256SUMS.txt` (2,218 entries) fully re-hashed.
- Git history, branches, tags, and the `fanfilm-for-jellyfin.bundle` inspected.

---

## 2. Verified Correct ✅

| # | Claim | Evidence | Verdict |
|---|---|---|---:|
| 1 | 29 HTTP endpoints | 29 `[HttpGet]`/`[HttpPost]`/`[HttpDelete]` attributes in `FanFilmApiController.cs` | ✅ |
| 2 | 112/112 tests pass | Re-run: `FanFilm.Tests.Unit` 111 + `FanFilm.Tests.Integration` 1 = **112 passed, 0 failed, 0 skipped** | ✅ |
| 3 | Build clean | `dotnet build -c Release`: **0 warnings, 0 errors** | ✅ |
| 4 | 419 inventory entries | `CanonicalInventoryData.json` contains exactly 419 `items` | ✅ |
| 5 | 77 original scrapers | `sources/en/`=32, `sources/pl/`=21, `filmkodi/…/sources/`=8, `filmkodi/…/disabled/`=16 → **77** | ✅ |
| 6 | 8 active provider implementations | 4 `ISourceProvider` classes in `src/FanFilm.Providers/` + 4 in `Scrapers/` = 8; `ProviderRegistry` aggregates exactly these | ✅ |
| 7 | Zero embedded API keys | `TmdbApiKey`, `TraktClientId`, `OpenSubtitlesApiKey` all default `string.Empty` | ✅ |
| 8 | `configPage.html` = 13,242 B | Exact byte match | ✅ |
| 9 | `Plugin.cs` = 53 LOC, `FanFilmApiController.cs` = 393 LOC | Exact line-count match | ✅ |
| 10 | All 14 commits in report §9 exist | `git log` confirms every hash | ✅ |
| 11 | Bug fixes §3 (11 bugs) | All fixes located in code: `GeneratedRegex` PL.LEKTOR pattern, `_resolve_original_root()`/`DIRECTORY_ALIASES`, `protected` members, `List<ISourceProvider>`, etc. | ✅ |
| 12 | Key files identical repo↔zip | `Plugin.cs`, `PluginServiceRegistrator.cs`, `configPage.html`, `explorerPage.html`, `CanonicalInventoryData.json` (252,495 B) all match | ✅ |
| 13 | No secrets exposed | No token/key/password literals anywhere in source | ✅ |
| 14 | 50 audited legacy scrapers (PL 19 + EN 31) | `ProviderRegistry` legacy descriptors confirm | ✅ |

**Code-level verdict:** the implementation is solid. The C# code, DI graph, tests, and data all check out.

---

## 3. Discrepancies Found ⚠️

### 3.1 Dead code with false documentation claims (most significant)

Three classes compile into the plugin assembly but are **never registered in DI** and never referenced outside their own file:

| Class | File | Documented claim | Reality |
|---|---|---|---|
| `FanFilmMovieMetadataProvider` | `Providers/FanFilmMetadataProviders.cs` | FF-17: "Loaded inside Jellyfin 12.4 Docker" | Not registered in `PluginServiceRegistrator` |
| `FanFilmSeriesMetadataProvider` | same | FF-17: same | Not registered |
| `CacheCleanupTask` | `FanFilmScheduledTasks.cs` | FF-18: "Registered as `IScheduledTask`" | Not registered |

`FEATURE_PARITY_MATRIX.md` marks FF-17 and FF-18 as `IMPLEMENTED_NOT_TESTED` with evidence strings that are **factually wrong** for the current code. Jellyfin does not auto-discover metadata providers or scheduled tasks without DI registration, so these classes are inert at runtime.

> **Impact:** low (no runtime effect), but the docs overstate the feature set. Either register them or downgrade FF-17/FF-18 to `CODE_PRESENT_NOT_WIRED`.

### 3.2 Orphaned `filmkodi` submodule

- `02_ORIGINAL_FANFILM_SOURCES/filmkodi` is a **gitlink** (mode 160000, commit `0162cde`) with **no `.gitmodules`** and an **empty directory** on disk.
- Consequence: all **1,638** `SHA256SUMS.txt` entries under `filmkodi/` are unverifiable (file missing).
- The 419-entry inventory was generated when the submodule still had content (or via the zip snapshot); re-running `build_canonical_inventory.py` now would produce different counts.

### 3.3 95 MB of redundant binary zips tracked in git

| Artifact | Size | Note |
|---|---:|---|
| `fanfilm_gdrive.zip` | 47 MB | Wraps the `Skórka/` zip |
| `Skórka/FANFILM_QWEN4_COMPLETE_PACKAGE.zip` | 48 MB | Full re-snapshot of the package (same 10 csproj) |

Together they account for ~95 MB of a 61 MB `.git` object store and 135 MB working tree. They are **double-packaged** (zip-in-zip) and redundant with the repo tree itself.

### 3.4 Stale paths and counts in documentation

| File | Stale claim | Actual |
|---|---|---|
| `RELEASE_ARTIFACT_HASHES.txt` | `builds/FanFilm.Jellyfin.Plugin-5.0.0.0.zip` | Artifact lives at `03_PREVIOUS_RELEASES/v1/` (hash itself matches) |
| `V5_COMPLETION_REPORT.md` §6 | zip = "481 KB, 61 files" | Actual zip = **485 KB, 62 entries** (regenerated in `5912414` *after* the report was written) |
| `V5_COMPLETION_REPORT.md` §6/§8 | "31/32 `.md` files" | **33** `.md` files in the zip |
| `V5_COMPLETION_REPORT.md` header | "14 commits ahead of `main`" | **16** commits ahead (2 post-report commits: `5912414`, `4125d66`) |
| `V5_COMPLETION_REPORT.md` §5 | "112/112" vs "111/111 passed" | Internal inconsistency (112 = 111 unit + 1 integration; the `test.sh` line quotes only the unit project) |
| `REST_API_REFERENCE.md` | "420-entry canonical" | **419** entries |
| `00_START_HERE/PROJECT_STATUS.md` | v4.0.0.0 / `db6326d` / 57 tests | v5 / `4125d66` / 112 tests |
| `FANFILM_COMPLETE_FEATURE_INVENTORY.md` | "FULLY IMPLEMENTED (pending build/test)" | Build and tests now complete |
| `BLOCKED_321_SECOND_PASS_AUDIT.md/.json` | 321 audited → 306 BLOCKED_LEGAL | Current inventory: 419 entries → 320 BLOCKED_LEGAL (doc is a v3.1-era artifact, never regenerated for v5) |

### 3.5 Version branding mismatch

The project is branded "v5" in docs and branch name, but **every assembly reports 4.0.0.0**: `csproj Version=4.0.0`, `deps.json` 4.0.0, `AssemblyVersion 4.0.0.0`, `Status` endpoint returns `"4.0.0"`. Cosmetic, but a consumer reading the DLL metadata sees v4.

### 3.6 `SHA256SUMS.txt` drift (expected)

11 of 579 verifiable files mismatch — all are files legitimately changed between the v4 packaging snapshot and v5 (`FanFilmSettings.cs`, `PluginServiceRegistrator.cs`, `CanonicalInventoryData.json`, `FullEcosystemTests.cs`, etc.). This is **expected drift**, not corruption, but the checksum file was never regenerated for v5.

### 3.7 Root README stub

Root `README.md` = 1 line (`# Fanfilm_for_jellyfim`). The real documentation lives inside `FANFILM_QWEN4_COMPLETE_PACKAGE/…/01_CURRENT_FANFILM_PROJECT/README.md`. A GitHub visitor sees a stub.

---

## 4. Repo Hygiene Summary

| Metric | Value |
|---|---:|
| `.git` size | 61 MB |
| Working tree | 135 MB |
| Binary zips tracked | 95 MB (2 files) |
| Remote branches | 2 (`main`, `feature/fanfilm-v5-rebuild`) |
| History bundle | 2.4 MB, 5 branches + 4 tags preserved ✅ |
| Uncommitted changes | none (clean tree) |
| `.gitignore` | covers `bin/`, `obj/`, `builds/*.zip` ✅ |

---

## 5. Release-Readiness Verdict

**GREEN — ship it**, with the caveats below.

The core product is verified end-to-end: clean build, green test suite, correct endpoint surface, honest data-driven inventory, no embedded secrets, and a self-contained release zip whose key files match the repo byte-for-byte. The 11 bug fixes documented in §3 of the report are all present in code.

**Recommended follow-ups (none blocking):**

1. **Register or remove** the 3 dead classes (`FanFilmMovieMetadataProvider`, `FanFilmSeriesMetadataProvider`, `CacheCleanupTask`) and correct FF-17/FF-18 evidence strings in `FEATURE_PARITY_MATRIX.md`.
2. **Fix the orphaned submodule** — either add `.gitmodules` for `filmkodi` or convert the gitlink to a tracked directory / remove it.
3. **Regenerate `SHA256SUMS.txt`** for the v5 tree so future audits start from truth.
4. **Update the stale counts** in `V5_COMPLETION_REPORT.md` §6 (485 KB / 62 entries / 33 md), `REST_API_REFERENCE.md` (419), and `00_START_HERE/PROJECT_STATUS.md` (v5 identity).
5. **Decide on version string** — bump assemblies to 5.0.0 or rebrand docs to "v5 release of 4.0.0" to remove ambiguity.
6. **Consider git-lfs or dropping the 95 MB zips** if repo clone size matters.

---

## 6. Audit Traceability

| Check | Command / evidence |
|---|---|
| Build | `dotnet build FanFilm.sln -c Release` → 0 warn / 0 err |
| Tests | `dotnet test` → 112 passed, 0 failed |
| Endpoints | `grep -c 'HttpGet\|HttpPost\|HttpDelete' FanFilmApiController.cs` → 29 |
| Inventory | `json.load(CanonicalInventoryData.json)['items']` → 419 |
| Scrapers | `find` over 4 source trees → 32+21+8+16 = 77 |
| Zip integrity | `zipfile.namelist()` → 60 files + 2 dirs; key-file hashes compared |
| SHA256SUMS | Full re-hash of 2,218 entries → 579 verifiable, 11 drift, 1,638 missing (filmkodi) |
| Dead code | `grep -rn` for each class across `src/` and `tests/` → zero external refs |
| Git history | `git log --oneline`, `git rev-list --count`, bundle inspection |
---

## 7. V5.1 Addendum — Disposition of Audit Findings (2026-12-28)

All seven discrepancies from §3 were resolved on `feature/fanfilm-v5.1-cleanup`:

| # | Finding | Disposition |
|---|---|---|
| 3.1 | Dead code (metadata/image providers + `CacheCleanupTask` never registered) | **FIXED** — all four registered in `PluginServiceRegistrator`; proven by `PluginServiceRegistratorTests` (5 tests). FF-17/FF-18 upgraded to `IMPLEMENTED` in `FEATURE_PARITY_MATRIX.md`. |
| 3.2 | Orphaned `filmkodi` gitlink | **FIXED** — content recovered from the verified source archive (commit `0162cde` of `mrknow/filmkodi` confirmed inside the embedded clone), flattened to 1613 tracked files, `.gitmodules` added. |
| 3.3 | 95 MB redundant zips | **ACCEPTED** — retained per "no deletions" rule; documented here. Candidate for git-lfs in a future pass. |
| 3.4 | Stale docs counts | **FIXED** — `REST_API_REFERENCE.md` (419), `PROJECT_STATUS.md` (v5.1 identity), `FANFILM_COMPLETE_FEATURE_INVENTORY.md` (verified), `V5_COMPLETION_REPORT.md` §5/§6 (485 KB / 62 entries / 33 md / 16 commits / 112 tests). |
| 3.5 | Version branding mismatch (4.0.0.0) | **FIXED** — all assemblies + endpoints now report `5.1.0` / `5.1.0.0`. |
| 3.6 | `SHA256SUMS.txt` drift | **FIXED** — regenerated from the actual tree: 2703 entries, all verified, self-reference excluded. |
| 3.7 | Root README stub | **FIXED** — expanded with quick start, layout table, and pointers. |

**V5.1 verification added:** live runtime smoke (network up) — 8/8 checks passed (TVMaze live search, AniList trending, Internet Archive browse, catalog categories, unified search, public-domain catalog, 8-provider registry, cache stats). Release artifact `FanFilm.Jellyfin.Plugin-5.1.0.zip` built, hashed, and recorded.

**Updated verdict: 🟢 GREEN — ship it.** 117/117 tests, 0 warnings, 0 errors, all audit findings dispositioned.
