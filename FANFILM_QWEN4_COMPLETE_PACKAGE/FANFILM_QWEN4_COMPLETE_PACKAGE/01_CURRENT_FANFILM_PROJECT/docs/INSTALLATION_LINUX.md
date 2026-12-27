# Installation Guide — Linux

## Requirements
- **Jellyfin Server 12.4** (`net10.0`).
- `unzip`.

## Fresh Install (`v2.0.0.0`)
```bash
chmod +x scripts/install-linux.sh
sudo ./scripts/install-linux.sh /var/lib/jellyfin/plugins
sudo systemctl restart jellyfin
```

## Upgrade from `v1.0.0.0`
```bash
sudo systemctl stop jellyfin
sudo cp -a "/var/lib/jellyfin/plugins/FanFilm for Jellyfin" "/var/lib/jellyfin/plugins/FanFilm for Jellyfin.v1.bak"
sudo ./scripts/install-linux.sh /var/lib/jellyfin/plugins
sudo systemctl start jellyfin
```

## Rollback to `v1.0.0.0`
```bash
sudo systemctl stop jellyfin
sudo rm -rf "/var/lib/jellyfin/plugins/FanFilm for Jellyfin"
sudo mv "/var/lib/jellyfin/plugins/FanFilm for Jellyfin.v1.bak" "/var/lib/jellyfin/plugins/FanFilm for Jellyfin"
sudo systemctl start jellyfin
```

## Uninstall
```bash
sudo systemctl stop jellyfin
sudo rm -rf "/var/lib/jellyfin/plugins/FanFilm for Jellyfin"
sudo systemctl start jellyfin
```
