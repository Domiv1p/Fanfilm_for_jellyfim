# Environment Audit

**Date:** 2026-12-27  
**Project:** FanFilm for Jellyfin

## Host & Hardware
| Property | Value |
|---|---|
| OS | Ubuntu 24.04.5 LTS (Noble Numbat) |
| Kernel | Linux 6.18.65 x86_64 |
| CPU | Intel(R) Xeon(R) CPU @ 2.30GHz (4 vCPUs) |
| RAM | 15 GiB total (15 GiB available, 8 GiB swap) |
| Disk | 98 GiB overlay (85 GiB available, 9% used) |

## Installed Toolchains
| Tool | Version / Status |
|---|---|
| Git | 2.56.1 |
| Python | 3.12.16 (`pip 26.3`) |
| .NET SDK | 8.0.134, **10.0.115** |
| .NET Runtimes | Microsoft.AspNetCore.App 8.0.34 / 10.0.15, Microsoft.NETCore.App 8.0.34 / 10.0.15 |
| Node.js | v22.23.5 (`npm 12.2.2`, `pnpm 12.21.0`, `yarn 1.22.22`) |
| Docker | 29.10.0 (daemon **RUNNING**) |
| Docker Compose | v5.8.0 |
| Java | OpenJDK 21.0.13.0.3 |
| Rust | rustc 1.100.0 |
| C/C++ | GCC 13.3.0, GNU Make 4.3, CMake 3.28.3 |
| Utilities | `curl 8.5.0`, `jq 1.7`, `zip`, `unzip`, `gh` CLI (authenticated) |

## Network & External Verification
- GitHub API (`https://api.github.com`): reachable (HTTP/2 200).
- Authenticated `gh` CLI: active (no unauthenticated rate-limit constraint).
- NuGet (`https://api.nuget.org`): reachable; `Jellyfin.Controller` and `Jellyfin.Model` `12.4.0` (`net10.0`) available.
- Docker Hub: reachable; `jellyfin/jellyfin:12.4` tag exists (HTTP/2 200).

## Implications for Build & Test Strategy
- **Target Jellyfin Server:** **12.4** (`net10.0`), the latest stable release as of October 26, 2026.
- **Full C# / .NET 10 Native Plugin:** Supported directly with zero extra toolchain installation.
- **Real Isolated Integration Testing:** Docker daemon is running, enabling an isolated `jellyfin/jellyfin:12.4` container (bound only to `127.0.0.1`, never exposed publicly) to validate plugin assembly loading, manifest parsing, REST API endpoints, and configuration UI.
- **Python Environment:** Python 3.12.16 is available for static auditing scripts and tooling. `pytest` is not preinstalled; xUnit (`dotnet test`) will be used for the .NET solution and Node/Python scripts for verification where needed.
