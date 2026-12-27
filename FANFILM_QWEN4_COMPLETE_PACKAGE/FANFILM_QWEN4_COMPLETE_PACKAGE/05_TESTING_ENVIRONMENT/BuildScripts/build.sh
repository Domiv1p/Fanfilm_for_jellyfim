#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

echo "=== Restoring & Building FanFilm for Jellyfin (Release) ==="
dotnet restore FanFilm.sln
dotnet build FanFilm.sln -c Release --no-restore
echo "=== Build complete ==="
