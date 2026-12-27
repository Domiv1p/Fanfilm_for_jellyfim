#!/usr/bin/env bash
set -euo pipefail

# Installs FanFilm for Jellyfin plugin into a Linux Jellyfin server plugins directory.
PLUGINS_DIR="${1:-/var/lib/jellyfin/plugins}"
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ZIP_PATH="$(ls -t "$SCRIPT_DIR"/../builds/FanFilm.Jellyfin.Plugin-*.zip 2>/dev/null | head -n 1 || true)"

if [ -z "$ZIP_PATH" ]; then
  echo "ERROR: Plugin ZIP not found in builds/. Run scripts/package.sh first." >&2
  exit 1
fi

TARGET="$PLUGINS_DIR/FanFilm for Jellyfin"
mkdir -p "$TARGET"
unzip -o "$ZIP_PATH" -d "$TARGET"
echo "Installed FanFilm for Jellyfin to: $TARGET"
echo "Restart Jellyfin Server to load the plugin (e.g. sudo systemctl restart jellyfin)."
