#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

VERSION="${1:-1.0.0.0}"
TIMESTAMP="$(date -u +%Y-%m-%dT%H:%M:%SZ)"
BUILDS_DIR="$ROOT_DIR/builds"
PLUGIN_STAGE="$BUILDS_DIR/plugin-stage"
PLUGIN_ZIP="$BUILDS_DIR/FanFilm.Jellyfin.Plugin-${VERSION}.zip"
RELEASE_ZIP="$BUILDS_DIR/FanFilm-for-Jellyfin-Release-${VERSION}.zip"

rm -rf "$PLUGIN_STAGE" "$PLUGIN_ZIP" "$RELEASE_ZIP"
mkdir -p "$PLUGIN_STAGE"

echo "=== Publishing FanFilm.Jellyfin.Plugin ==="
dotnet publish src/FanFilm.Jellyfin.Plugin/FanFilm.Jellyfin.Plugin.csproj -c Release -o "$PLUGIN_STAGE"

echo "=== Generating plugin meta.json ==="
cat > "$PLUGIN_STAGE/meta.json" << EOF
{
  "category": "General",
  "changelog": "Initial native Jellyfin 12.4 release of FanFilm for Jellyfin (zero Kodi dependency).",
  "description": "Independent Jellyfin recreation of FanFilm: movie/TV discovery catalogs, unified search, metadata providers, modular authorized source providers, playback resolution, and .strm library export.",
  "guid": "a4f7c912-8b3d-4e56-9a10-7c2e5f8d3b41",
  "imageUrl": "",
  "name": "FanFilm for Jellyfin",
  "overview": "Complete FanFilm ecosystem natively for Jellyfin.",
  "owner": "FanFilm-for-Jellyfin",
  "targetAbi": "12.4.0.0",
  "timestamp": "${TIMESTAMP}",
  "version": "${VERSION}"
}
EOF

echo "=== Creating Jellyfin plugin ZIP ==="
(cd "$PLUGIN_STAGE" && zip -q -r "$PLUGIN_ZIP" .)
CHECKSUM="$(md5sum "$PLUGIN_ZIP" | awk '{print $1}')"
echo "Plugin ZIP: $PLUGIN_ZIP (md5: $CHECKSUM)"

echo "=== Creating Jellyfin repository manifest.json ==="
cat > "$BUILDS_DIR/manifest.json" << EOF
[
  {
    "guid": "a4f7c912-8b3d-4e56-9a10-7c2e5f8d3b41",
    "name": "FanFilm for Jellyfin",
    "overview": "Complete FanFilm ecosystem natively for Jellyfin.",
    "description": "Independent Jellyfin recreation of FanFilm without Kodi.",
    "owner": "FanFilm-for-Jellyfin",
    "category": "General",
    "versions": [
      {
        "version": "${VERSION}",
        "changelog": "Initial native Jellyfin 12.4 release.",
        "targetAbi": "12.4.0.0",
        "sourceUrl": "FanFilm.Jellyfin.Plugin-${VERSION}.zip",
        "checksum": "${CHECKSUM}",
        "timestamp": "${TIMESTAMP}"
      }
    ]
  }
]
EOF

echo "=== Creating complete downloadable release archive ==="
zip -q -r "$RELEASE_ZIP" \
  FanFilm.sln \
  src \
  tests \
  docs \
  scripts \
  test-environment \
  README.md \
  CHANGELOG.md \
  PROJECT_STATE.md \
  NEXT_ACTIONS.md \
  builds/manifest.json \
  "builds/FanFilm.Jellyfin.Plugin-${VERSION}.zip" \
  -x "*/bin/*" "*/obj/*" "*/test-environment/config/*" "*/test-environment/cache/*" "*/test-environment/media/*"

echo "Release Archive: $RELEASE_ZIP"
ls -lh "$BUILDS_DIR"
