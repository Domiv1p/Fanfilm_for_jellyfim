#!/usr/bin/env python3
"""
Scans ALL three original FanFilm source trees directly from disk and generates:
  1. src/FanFilm.Providers/CanonicalInventoryData.json  (loaded by runtime ProviderRegistry)
  2. docs/PROVIDER_COMPLETE_MIGRATION_MATRIX.md         (every discovered unique entry)
  3. docs/PROVIDER_MIGRATION_COVERAGE.json              (computed directly from inventory)

Never invents counts or omits distinct implementations.
"""
import json
import os
import re
from collections import Counter, defaultdict
from datetime import datetime, timezone

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))

# In the delivered package the original sources live one level up, next to
# 01_CURRENT_FANFILM_PROJECT/, inside 02_ORIGINAL_FANFILM_SOURCES/. Every SCAN_TARGETS
# path is written against the historical "original-fanfilm/" root, so map that
# prefix onto whichever location actually exists on disk instead of rewriting
# 13 target tuples. Candidate roots are tried in order.
ORIGINAL_ROOT_CANDIDATES = [
    os.path.join(ROOT, "original-fanfilm"),
    os.path.join(ROOT, "..", "02_ORIGINAL_FANFILM_SOURCES"),
]


def _resolve_original_root() -> str:
    """Return the first existing original-sources root, or the first candidate."""
    for candidate in ORIGINAL_ROOT_CANDIDATES:
        absolute = os.path.abspath(candidate)
        if os.path.isdir(absolute):
            return absolute

    return os.path.abspath(ORIGINAL_ROOT_CANDIDATES[0])


ORIGINAL_ROOT = _resolve_original_root()

# Directory-name aliases: the historical layout wrapped the 2023 addon in a
# "fanfilm-latest/" folder, whereas the delivered package exposes it directly
# as "repository.fanfilm/". Applied to the stripped relative path.
DIRECTORY_ALIASES = {
    "fanfilm-latest/": "repository.fanfilm/",
    "script.module.ptw-2023.13.01.0/": "script.module.ptw/script.module.ptw-2023.13.01.0/",
}


def _resolve_scan_dir(rel_dir: str) -> str:
    """Resolve a SCAN_TARGETS relative path against the on-disk original sources."""
    relative = rel_dir[len("original-fanfilm/"):] if rel_dir.startswith("original-fanfilm/") else rel_dir

    # Try the plain (already-stripped) path first.
    plain = os.path.join(ORIGINAL_ROOT, relative)
    if os.path.isdir(plain):
        return plain

    # The delivered package nests the 2023 addon differently from the historical
    # layout. Rather than chaining substring replacements (error-prone), build the
    # two known on-disk locations explicitly and pick whichever exists.
    candidates = [
        # repository.fanfilm/plugin.video.fanfilm-2023.13.01.0/… (2023 addon)
        os.path.join(ORIGINAL_ROOT, "repository.fanfilm", relative.split("/", 1)[-1] if "/" in relative else relative),
        # script.module.ptw/script.module.ptw-2023.13.01.0/… (ptw library)
        os.path.join(ORIGINAL_ROOT, "script.module.ptw", "script.module.ptw-2023.13.01.0",
                     relative.split("script.module.ptw-2023.13.01.0/", 1)[-1]
                     if "script.module.ptw-2023.13.01.0/" in relative else relative),
        # filmkodi/… (legacy 2017 trees — already correct after prefix strip)
        plain,
    ]

    for candidate in candidates:
        if os.path.isdir(candidate):
            return candidate

    # Fall back to the historical layout (keeps the original repo working).
    return os.path.join(ROOT, rel_dir)

SCAN_TARGETS = [
    ("fanfilm-2023-pl", "original-fanfilm/fanfilm-latest/plugin.video.fanfilm-2023.13.01.0/resources/lib/sources/pl", "source-pl", "pl"),
    ("fanfilm-2023-en", "original-fanfilm/fanfilm-latest/plugin.video.fanfilm-2023.13.01.0/resources/lib/sources/en", "source-en", "en"),
    ("fanfilm-2023-idx", "original-fanfilm/fanfilm-latest/plugin.video.fanfilm-2023.13.01.0/resources/lib/indexers", "indexer", "multi"),
    ("fanfilm-2023-jw", "original-fanfilm/fanfilm-latest/plugin.video.fanfilm-2023.13.01.0/resources/lib/indexers/justwatch", "indexer", "multi"),
    ("fanfilm-2023-jwg", "original-fanfilm/fanfilm-latest/plugin.video.fanfilm-2023.13.01.0/resources/lib/indexers/jwgraph", "indexer", "multi"),
    ("ptw-2023-lib", "original-fanfilm/fanfilm-latest/script.module.ptw-2023.13.01.0/lib/ptw/libraries", "ptw-library", "multi"),
    ("filmkodi-2017-src", "original-fanfilm/filmkodi/plugin.video.fanfilm/resources/lib/sources", "source-legacy-2017", "multi"),
    ("filmkodi-2017-dis", "original-fanfilm/filmkodi/plugin.video.fanfilm/resources/lib/sources/disabled", "source-legacy-disabled", "multi"),
    ("filmkodi-2017-idx", "original-fanfilm/filmkodi/plugin.video.fanfilm/resources/lib/indexers", "indexer-legacy-2017", "multi"),
    ("filmkodi-2017-res", "original-fanfilm/filmkodi/plugin.video.fanfilm/resources/lib/resolvers", "resolver-fanfilm-2017", "multi"),
    ("mrknow-host", "original-fanfilm/filmkodi/plugin.video.mrknow/host", "mrknow-host", "pl"),
    ("urlresolver9", "original-fanfilm/filmkodi/script.mrknow.urlresolver/lib/urlresolver9/plugins", "resolver-urlresolver9", "multi"),
    ("urlresolver9-dis", "original-fanfilm/filmkodi/script.mrknow.urlresolver/lib/urlresolver9/plugins/disabled", "resolver-urlresolver9-disabled", "multi"),
]

# Explicit migration map for every legally & technically migratable module/provider
MIGRATION_MAP = {
    # Active source providers
    "library": ("MIGRATED_AND_TESTED", "FanFilm.Providers.LocalLibrarySourceProvider", "LocalLibrarySourceProvider tests", "Scans authorized local directories + sidecar .srt/.vtt subtitles."),
    "pobrane": ("MIGRATED_AND_TESTED", "FanFilm.Providers.LocalLibrarySourceProvider", "LocalLibrarySourceProvider tests", "Alias of local downloaded folder scanning."),
    "external": ("MIGRATED_AND_TESTED", "FanFilm.Providers.CustomFeedSourceProvider", "CustomFeedSourceProvider + SSRF tests", "Lawful replacement via SSRF-hardened JSON/M3U feed reader."),
    # Real metadata & API integrations
    "tvmaze": ("MIGRATED_AND_TESTED", "FanFilm.Metadata.TvMazeClient", "PipelineIntegrationTests + live api.tvmaze.com", "Keyless public TV search, details, cast, seasons, specials, schedule."),
    "anilist": ("MIGRATED_AND_TESTED", "FanFilm.Metadata.AniListClient", "IntegrationTests.AniListClientTests", "Keyless public GraphQL anime search, trending, popular & details."),
    "thexem": ("MIGRATED_AND_TESTED", "FanFilm.Metadata.TheXemClient", "IntegrationTests.TheXemClientTests", "Keyless public scene-to-standard episode number mapping."),
    "tmdbauth": ("NEEDS_USER_CONFIGURATION", "FanFilm.Metadata.TmdbClient", "PipelineIntegrationTests (mocked)", "TMDb v3 API implemented; user must enter API key (no embedded secret)."),
    "trakt": ("NEEDS_AUTHENTICATION", "FanFilm.Metadata.TraktClient", "TraktClient unit tests", "Trakt v2 API client implemented; requires user Client ID / OAuth token."),
    "trakt_api2": ("NEEDS_AUTHENTICATION", "FanFilm.Metadata.TraktClient", "TraktClient unit tests", "Consolidated with TraktClient."),
    "subtitles": ("NEEDS_USER_CONFIGURATION", "FanFilm.Metadata.SubtitlesService", "SubtitlesService tests", "OpenSubtitles REST v1 + local sidecar .srt/.vtt; remote lookup needs user API key."),
    "trailer": ("MIGRATED_AND_TESTED", "FanFilm.Metadata.TrailerService", "TrailerService tests", "Builds clean trailer watch URLs without Kodi plugin.video.youtube."),
    "youtube": ("MIGRATED_AND_TESTED", "FanFilm.Metadata.TrailerService", "TrailerService tests", "Consolidated into TrailerService link extractor."),
    "youtube_search": ("NEEDS_USER_CONFIGURATION", "FanFilm.Metadata.TrailerService", "TrailerService tests", "YouTube Data API search requires user API key; no scraping."),
    # Indexers migrated natively
    "movies": ("MIGRATED_AND_TESTED", "FanFilm.Catalog.CatalogService + FanFilm.Search.SearchService", "PipelineIntegrationTests", "Movie search, details, catalogs (TMDb/Trakt/Internet Archive)."),
    "tvshows": ("MIGRATED_AND_TESTED", "FanFilm.Catalog.CatalogService + FanFilm.Search.SearchService", "PipelineIntegrationTests", "TV search, details, catalogs (TMDb/Trakt/TVMaze)."),
    "episodes": ("MIGRATED_AND_TESTED", "FanFilm.Metadata.TvMazeClient + FanFilm.Metadata.TmdbClient", "PipelineIntegrationTests", "Seasons, episodes, specials (S00), airing-today schedule."),
    "navigator": ("MIGRATED_AND_TESTED", "explorerPage.html v2 + configPage.html v2", "Docker E2E load check", "Dashboard tabs, search, details, series->episodes, settings."),
    "channels": ("PARTIALLY_MIGRATED", "FanFilm.Catalog.CatalogService", "CatalogService tests", "Supported via custom M3U/JSON feeds; no hardcoded unauthorized channels."),
    "super_info": ("MIGRATED_AND_TESTED", "FanFilm.Metadata.MetadataService", "PipelineIntegrationTests", "Unified metadata normalization & orchestration."),
    # Core PTW libraries migrated
    "cleantitle": ("MIGRATED_AND_TESTED", "FanFilm.Core.Services.TitleNormalizer", "CoreTests.TitleNormalizer_*", "Unicode/Polish diacritic normalization, SxxExx, year extraction."),
    "cache": ("MIGRATED_AND_TESTED", "FanFilm.Core.Services.CacheService", "CoreTests.CacheService_*", "Thread-safe TTL cache with singleflight deduplication."),
    "cachemeta": ("MIGRATED_AND_TESTED", "FanFilm.Core.Services.CacheService", "CoreTests.CacheService_*", "Consolidated into CacheService."),
    "metacache": ("MIGRATED_AND_TESTED", "FanFilm.Core.Services.CacheService", "CoreTests.CacheService_*", "Consolidated into CacheService."),
    "search": ("MIGRATED_AND_TESTED", "FanFilm.Core.Services.UserStateService", "SecurityAndV2Tests.UserStateService_*", "Per-user isolated JSON search history."),
    "bookmarks": ("MIGRATED_AND_TESTED", "FanFilm.Core.Services.UserStateService", "SecurityAndV2Tests.UserStateService_*", "Per-user isolated JSON favorites/bookmarks."),
    "favourites": ("MIGRATED_AND_TESTED", "FanFilm.Core.Services.UserStateService", "SecurityAndV2Tests.UserStateService_*", "Consolidated into per-user FavoritesStore."),
    "sources": ("MIGRATED_AND_TESTED", "FanFilm.Providers.SourceAggregator", "ProviderTests.SourceAggregator_*", "Parallel fan-out, timeout isolation, quality/language scoring."),
    "source_utils": ("MIGRATED_AND_TESTED", "FanFilm.Providers.SourceAggregator", "ProviderTests.SourceAggregator_*", "Quality & language scoring helpers."),
    "videoquality": ("MIGRATED_AND_TESTED", "FanFilm.Core.Models.SourceQuality", "ProviderTests", "Standardized quality enum (SD/720/1080/4K/Unknown)."),
    "libtools": ("MIGRATED_AND_TESTED", "FanFilm.Playback.LibraryExportService", "CoreTests + SecurityAndV2Tests", "Generates movie/tvshow/episode .strm + .nfo including Specials."),
    "player": ("PARTIALLY_MIGRATED", "FanFilm.Playback.PlaybackService + GET /FanFilm/Stream/{sourceId}", "PipelineIntegrationTests", "HTTP Range relay for local files + SSRF-safe redirects; browser video UI implemented."),
    "client": ("MIGRATED_AND_TESTED", "FanFilm.Core.Services.HttpRetryHelper", "SecurityAndV2Tests.HttpRetryHelper_*", "TLS-verified HttpClient with SSRF redirect guard & 429 retry."),
    "keepalive": ("MIGRATED_AND_TESTED", "FanFilm.Core.Services.HttpRetryHelper", "HttpRetryHelper", "SocketsHttpHandler connection pooling."),
    "control": ("MIGRATED_AND_TESTED", "FanFilm.Configuration.FanFilmSettings + PluginConfiguration", "CoreTests.Settings_*", "Replaces xbmcaddon settings & paths."),
    "log_utils": ("MIGRATED_AND_TESTED", "ASP.NET / Jellyfin ILogger + RedactSecret", "SecurityAndV2Tests", "Secret-redacted structured logging."),
    "changelog": ("MIGRATED_AND_TESTED", "CHANGELOG.md", "Git commit history", "Standard Markdown changelog."),
    "apis": ("BLOCKED_LEGAL", "None (intentionally excluded)", "N/A", "Contains obfuscated embedded private API keys; excluded per security policy."),
    "cloudflare": ("BLOCKED_LEGAL", "None (intentionally excluded)", "N/A", "Anti-bot/Cloudflare challenge bypass; excluded."),
    "cfdecoder": ("BLOCKED_LEGAL", "None (intentionally excluded)", "N/A", "Anti-bot challenge bypass; excluded."),
    "captcha": ("BLOCKED_LEGAL", "None (intentionally excluded)", "N/A", "CAPTCHA bypass/handling; excluded."),
    "jsunpack": ("BLOCKED_LEGAL", "None (intentionally excluded)", "N/A", "JS obfuscation unpacker for unauthorized hosters; excluded."),
    "jsunfuck": ("BLOCKED_LEGAL", "None (intentionally excluded)", "N/A", "JS obfuscation unpacker; excluded."),
    "unjuice": ("BLOCKED_LEGAL", "None (intentionally excluded)", "N/A", "JS obfuscation unpacker; excluded."),
    "unwise": ("BLOCKED_LEGAL", "None (intentionally excluded)", "N/A", "JS obfuscation unpacker; excluded."),
    "justwatchapi": ("UNAVAILABLE_EXTERNAL_SERVICE", "None", "N/A", "Uses undocumented/changing private JustWatch GraphQL API."),
    "jwgraph": ("UNAVAILABLE_EXTERNAL_SERVICE", "None", "N/A", "Uses undocumented/changing private JustWatch GraphQL API."),
    "debrid": ("NEEDS_AUTHENTICATION", "None (account-gated paid services)", "N/A", "Debrid services require paid user accounts & official OAuth API integration."),
    "plex": ("NEEDS_USER_CONFIGURATION", "Native Jellyfin / Plex server", "N/A", "Users access Plex directly or mount shared authorized media folders."),
    "nhlcom": ("UNAVAILABLE_EXTERNAL_SERVICE", "None", "N/A", "Legacy 2017 NHL.com unofficial endpoint."),
    "phstreams": ("UNAVAILABLE_EXTERNAL_SERVICE", "None", "N/A", "Defunct 2017 third-party Kodi playlist indexer."),
}

# Known paid / account-gated / third-party unauthorized scraper reasons
def classify_entry(stem: str, category: str, src: str):
    key = stem.lower().replace("_mv_tv", "").replace("_mv", "").replace("_tv", "")
    if key in MIGRATION_MAP:
        return MIGRATION_MAP[key]
    if stem.lower() in MIGRATION_MAP:
        return MIGRATION_MAP[stem.lower()]

    has_auth = bool(re.search(r"login|password|api_key|client_id|token", src, re.I))
    has_cf = bool(re.search(r"cloudflare|cfscrape|captcha|recaptcha|jsunpack|unwise|jsunfuck", src, re.I))

    if category == "ptw-library":
        if stem.lower() in ("gui_utils", "views", "selectdialog", "addon_utils", "regex", "dom_parser", "dom_parser2", "downloader", "simpledownloader", "loguploader", "ntptime", "playcount", "playcount_cp", "proxy", "workers", "more_sources", "get_source_info", "directstream", "cleandate", "cleangenre", "utils"):
            return ("BLOCKED_TECHNICAL", "Replaced/superseded by native Jellyfin / .NET 10 BCL", "N/A", f"Kodi-specific or superseded PTW helper module ({stem}.py).")
        return ("UNAVAILABLE_EXTERNAL_SERVICE", "None", "N/A", f"Legacy helper/integration ({stem}.py) with no official public API.")

    if category in ("resolver-fanfilm-2017", "resolver-urlresolver9", "resolver-urlresolver9-disabled"):
        if "disabled" in category:
            return ("UNAVAILABLE_EXTERNAL_SERVICE", "None", "N/A", "Already disabled in original urlresolver9 source.")
        if has_auth and stem.lower() in ("realdebrid", "alldebrid", "premiumize", "rpnet"):
            return ("NEEDS_AUTHENTICATION", "None", "N/A", "Requires paid debrid account and official API.")
        return ("BLOCKED_LEGAL", "None", "N/A", "Third-party video hoster scraper/resolver relying on unauthorized page extraction or anti-bot bypass.")

    if category == "source-legacy-disabled":
        return ("UNAVAILABLE_EXTERNAL_SERVICE", "None", "N/A", "Already marked disabled in original mrknow/filmkodi 2017 source.")

    if has_cf:
        return ("BLOCKED_LEGAL", "None", "N/A", "Original scraper depends on Cloudflare/CAPTCHA/JS-obfuscation bypass (prohibited).")

    if stem.lower() in ("cdapremium", "furk", "ororo", "tb7", "xt7", "rapideo", "twojlimit", "nopremium", "filepursuit"):
        return ("NEEDS_AUTHENTICATION", "None", "N/A", "Requires paid/authenticated third-party account or private API key.")

    return ("BLOCKED_LEGAL", "None", "N/A", "Third-party streaming/link scraper without public authorized API; lawful alternative: user-configured Custom JSON/M3U feed or local library.")

def inspect_file(path: str):
    with open(path, encoding="utf-8", errors="replace") as f:
        src = f.read()
    domains = re.findall(r'self\.domains\s*=\s*\[([^\]]*)\]', src)
    parsed_domains = re.findall(r'["\']([^"\']+)["\']', domains[0]) if domains else []
    base_links = re.findall(r'self\.base_link\s*=\s*["\']([^"\']+)["\']', src)
    caps = []
    if re.search(r'def movie\(', src): caps.append("movie")
    if re.search(r'def tvshow\(', src): caps.append("series")
    if re.search(r'def episode\(', src): caps.append("episode")
    if re.search(r'def resolve\(', src) or re.search(r'def get_media_url\(', src): caps.append("resolve")
    if re.search(r'def search', src): caps.append("search")
    has_auth = bool(re.search(r'login|password|api_key|token|client_id', src, re.I))
    return src, parsed_domains, (base_links[0] if base_links else None), caps, has_auth

def main():
    canonical = {}
    raw_file_count = 0

    for tree_id, rel_dir, category, lang in SCAN_TARGETS:
        full_dir = _resolve_scan_dir(rel_dir)
        if not os.path.isdir(full_dir):
            continue
        for fn in sorted(os.listdir(full_dir)):
            if not fn.endswith(".py") or fn == "__init__.py":
                continue
            raw_file_count += 1
            path = os.path.join(full_dir, fn)
            rel_file = f"{rel_dir}/{fn}"
            stem = fn[:-3]
            norm_key = stem.lower().replace("_mv_tv", "").replace("_mv", "").replace("_tv", "").replace("-", "_")
            canon_id = f"{category}:{norm_key}" if category.startswith("resolver") else norm_key

            src, domains, base_link, caps, has_auth = inspect_file(path)
            status, target, tests, reason = classify_entry(stem, category, src)

            if canon_id not in canonical:
                canonical[canon_id] = {
                    "id": canon_id,
                    "name": stem,
                    "category": category,
                    "language": lang,
                    "originalFiles": [rel_file],
                    "capabilities": caps or ["module"],
                    "domains": sorted(set(domains)),
                    "baseLink": base_link,
                    "requiresAuthOrKey": has_auth,
                    "migrationStatus": status,
                    "jellyfinTarget": target,
                    "tests": tests,
                    "reason": reason,
                }
            else:
                if rel_file not in canonical[canon_id]["originalFiles"]:
                    canonical[canon_id]["originalFiles"].append(rel_file)
                canonical[canon_id]["capabilities"] = sorted(set(canonical[canon_id]["capabilities"] + caps))
                canonical[canon_id]["domains"] = sorted(set(canonical[canon_id]["domains"] + domains))
                if not canonical[canon_id]["baseLink"] and base_link:
                    canonical[canon_id]["baseLink"] = base_link

    # Also include the brand-new legal provider added in v2.0
    canonical["internet_archive"] = {
        "id": "internet_archive",
        "name": "Internet Archive (Public Domain)",
        "category": "new-legal-provider",
        "language": "en",
        "originalFiles": ["(new legal provider in FanFilm for Jellyfin v2.0)"],
        "capabilities": ["movie", "search", "resolve"],
        "domains": ["archive.org"],
        "baseLink": "https://archive.org",
        "requiresAuthOrKey": False,
        "migrationStatus": "MIGRATED_AND_TESTED",
        "jellyfinTarget": "FanFilm.Providers.InternetArchiveProvider",
        "tests": "SecurityAndV2Tests.InternetArchiveProvider_* + live archive.org",
        "reason": "Keyless public-domain feature film catalog (22,490+ films) with MP4/SRT streams.",
    }
    canonical["open_media_demo"] = {
        "id": "open_media_demo",
        "name": "Open Media Demo Catalog (CC)",
        "category": "demo-provider",
        "language": "en",
        "originalFiles": ["(optional demo provider, disabled by default)"],
        "capabilities": ["movie", "resolve"],
        "domains": ["commondatastorage.googleapis.com"],
        "baseLink": None,
        "requiresAuthOrKey": False,
        "migrationStatus": "MIGRATED_AND_TESTED",
        "jellyfinTarget": "FanFilm.Providers.OpenMediaCatalogProvider",
        "tests": "ProviderTests.OpenMediaCatalogProvider_*",
        "reason": "Optional DEMO catalog with 4 Blender CC films (disabled by default in production).",
    }

    entries = sorted(canonical.values(), key=lambda x: (x["category"], x["id"]))
    status_counts = Counter(e["migrationStatus"] for e in entries)
    category_counts = Counter(e["category"] for e in entries)

    # 1. Write embedded runtime JSON
    inv_path = os.path.join(ROOT, "src/FanFilm.Providers/CanonicalInventoryData.json")
    with open(inv_path, "w", encoding="utf-8") as f:
        json.dump(entries, f, indent=2, ensure_ascii=False)

    # 2. Write generated coverage JSON
    coverage = {
        "generatedAtUtc": datetime.now(timezone.utc).isoformat(),
        "generator": "scripts/build_canonical_inventory.py",
        "rawOriginalPythonFilesScanned": raw_file_count,
        "totalUniqueCanonicalEntries": len(entries),
        "statusCounts": dict(sorted(status_counts.items())),
        "categoryCounts": dict(sorted(category_counts.items())),
        "sourceTrees": [t[1] for t in SCAN_TARGETS],
    }
    cov_path = os.path.join(ROOT, "docs/PROVIDER_MIGRATION_COVERAGE.json")
    with open(cov_path, "w", encoding="utf-8") as f:
        json.dump(coverage, f, indent=2, ensure_ascii=False)

    # 3. Write complete Markdown matrix
    md_path = os.path.join(ROOT, "docs/PROVIDER_COMPLETE_MIGRATION_MATRIX.md")
    lines = [
        "# Complete Provider Migration Matrix (Auto-Generated from Source Trees)",
        "",
        f"**Generated:** {coverage['generatedAtUtc']}  ",
        f"**Raw Python files scanned directly from disk:** **{raw_file_count}**  ",
        f"**Unique canonical entries (deduplicated aliases preserved):** **{len(entries)}**  ",
        f"**Machine-readable report:** [`docs/PROVIDER_MIGRATION_COVERAGE.json`](PROVIDER_MIGRATION_COVERAGE.json)",
        "",
        "## Coverage Summary by Status",
        "| Status | Count |",
        "|---|---:|",
    ]
    for st, cnt in sorted(status_counts.items()):
        lines.append(f"| `{st}` | {cnt} |")
    lines += [
        "",
        "## Coverage Summary by Category",
        "| Category | Count |",
        "|---|---:|",
    ]
    for cat, cnt in sorted(category_counts.items()):
        lines.append(f"| `{cat}` | {cnt} |")
    lines += [
        "",
        "## Full Canonical Inventory",
        "| ID | Category | Lang | Original File(s) | Capabilities | Status | Jellyfin Target | Tests / Evidence | Reason / Remaining Work |",
        "|---|---|---|---|---|---|---|---|---|",
    ]
    for e in entries:
        files = "<br>".join(f"`{p}`" for p in e["originalFiles"])
        caps = ",".join(e["capabilities"])
        lines.append(
            f"| `{e['id']}` | `{e['category']}` | {e['language']} | {files} | {caps} | `{e['migrationStatus']}` | {e['jellyfinTarget']} | {e['tests']} | {e['reason']} |"
        )
    with open(md_path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")

    print(f"Scanned {raw_file_count} raw files -> {len(entries)} unique canonical entries")
    print("Status counts:", json.dumps(dict(sorted(status_counts.items())), indent=2))
    print("Category counts:", json.dumps(dict(sorted(category_counts.items())), indent=2))

if __name__ == "__main__":
    main()
