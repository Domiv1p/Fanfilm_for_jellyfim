# Installation Guide — Docker

## Requirements
- Docker Engine & Docker Compose v2+.
- Jellyfin image `jellyfin/jellyfin:12.4`.

## Quick Start (Isolated Localhost Test Environment)
```bash
docker compose -f test-environment/docker-compose.yml up -d
```
Note: The plugin mount MUST be writable (no `:ro`) because Jellyfin updates `meta.json` during plugin initialization.

## Verify Plugin Load
```bash
curl -s http://127.0.0.1:8096/health
curl -s http://127.0.0.1:8096/FanFilm/Status
docker logs fanfilm-jellyfin-test | grep -i fanfilm
```

## Upgrade / Rollback
Swap the contents of `builds/plugin-stage` (or extract `FanFilm.Jellyfin.Plugin-1.0.0.0.zip` to roll back) and run:
```bash
docker compose -f test-environment/docker-compose.yml restart jellyfin
```
