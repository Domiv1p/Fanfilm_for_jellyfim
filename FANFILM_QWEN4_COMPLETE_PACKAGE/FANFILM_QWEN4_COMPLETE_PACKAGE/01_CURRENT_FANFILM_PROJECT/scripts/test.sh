#!/usr/bin/env bash
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT_DIR"

echo "=== Running FanFilm for Jellyfin Automated Tests ==="
dotnet test FanFilm.sln -c Release --no-restore --verbosity normal
echo "=== All tests passed ==="
