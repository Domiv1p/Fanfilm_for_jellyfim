# Project Status Summary (`v5.1.0`)

- **Current Version:** `5.1.0` (AssemblyVersion `5.1.0.0`)
- **Branch:** `feature/fanfilm-v5.1-cleanup`
- **HEAD Commit:** see `git rev-parse HEAD` (V5.1 cleanup line, built on `feature/fanfilm-v5-rebuild` @ `4125d66`)
- **Build (`Release`, `net10.0`):** SUCCEEDED (`0` warnings, `0` errors)
- **Automated Tests:** `117/117` passed (`116` unit incl. 5 DI-wiring tests + `1` integration)
- **Live Jellyfin 12.4 Docker Verification:** NOT TESTED in this environment — see `docs/V5_COMPLETION_REPORT.md` §10 for the v4-era Docker run (13 endpoints authenticated 200) and the V5.1 runtime procedure in `FANFILM_V5.1_COMPLETION_REPORT.md`.
- **Registered in DI:** 8 source providers + 2 remote metadata providers + 1 image provider + 1 scheduled task (all proven by `tests/Unit/PluginServiceRegistratorTests.cs`).
- **Canonical Inventory:** 419 entries (33 MIGRATED_AND_TESTED, 320 BLOCKED_LEGAL, 22 UNAVAILABLE_EXTERNAL_SERVICE, 21 BLOCKED_TECHNICAL, 17 NEEDS_AUTHENTICATION, 4 NEEDS_USER_CONFIGURATION, 2 PARTIALLY_MIGRATED).
- **Known Gaps:** Visual browser UI check not run; native Android/Android TV not tested (no device/emulator); live authenticated TMDb/Trakt/OpenSubtitles require user keys; 320 BLOCKED_LEGAL scrapers remain un-migrated by design.
