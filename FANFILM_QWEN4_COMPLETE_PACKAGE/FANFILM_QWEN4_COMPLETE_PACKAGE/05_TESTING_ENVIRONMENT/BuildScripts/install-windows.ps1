param(
    [string]$PluginsDir = "$env:ProgramData\Jellyfin\Server\plugins"
)

$ErrorActionPreference = "Stop"
$ScriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$BuildsDir = Join-Path $ScriptDir "..\builds"
$ZipFile = Get-ChildItem -Path $BuildsDir -Filter "FanFilm.Jellyfin.Plugin-*.zip" | Sort-Object LastWriteTime -Descending | Select-Object -First 1

if (-not $ZipFile) {
    Write-Error "Plugin ZIP not found in builds\. Run scripts\package.sh first."
}

$Target = Join-Path $PluginsDir "FanFilm for Jellyfin"
New-Item -ItemType Directory -Force -Path $Target | Out-Null
Expand-Archive -Path $ZipFile.FullName -DestinationPath $Target -Force
Write-Host "Installed FanFilm for Jellyfin to: $Target"
Write-Host "Restart Jellyfin Server to load the plugin."
