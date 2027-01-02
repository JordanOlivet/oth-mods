# Roadmap

The one ordered list of the planned work; the rule is in the common process rules, "Roadmap". States: `[ ]` todo, `[~]` in progress, `[x]` done and verified, `[-]` dropped (with the reason).

## v0.3.1

- [x] R-29 CI and the check no longer fail when a package source is down, as `nuget.samboy.dev` was on 2026-12-31, as long as the packages were fetched before: the audit only warns, and CI keeps its packages from run to run
- [x] R-34 The game's native Linux version sometimes crashes at its start with BepInEx be.794 (8 of 32 starts on the Steam Deck): the cause, and what to do for the players (the launcher 0.1.2 corrects BepInEx; journal 2027-01-02-r34-native-start-crash)
- [x] R-32 The six command files that need OTH Mod Manager on (`r6-e7-kept-input`, `r6-e8-1-off`, `r6-e8-2-on`, `r6-e8-3-back`, `r6-e9-1-on`, `r6-e9-2-names`) run without it, since the players turned it off
- [x] R-33 OTH.CoDriver: the virtual Xbox pad on the native Linux game, where `pad device xbox` failed ("Cannot find control layout 'XInputControllerWindows'"; ADR-030)
- [x] R-11 OTH.PebbleMultiplier: test a refund from Upgrade Refund in the game: multiplied, `tests/e2e/r11-refund.cmd` (journal 2026-12-04-pebble-multiplier-bootstrap)

## v0.4.0

- [ ] R-5 Rework Wet World, last, after the other mods: only what the game does not do by itself (the user's word, 2026-12-28); the spec is written (`docs/specs/WetWorld.md`, journal 2026-12-23-r5-wet-world)

## Not scheduled

Nothing for now.

## Dropped

- [-] R-10 The mods disabled after a trial: GunthersPlus, QuickShift, the Salochi cars and fixes: none comes back, they stay off (the user's word, 2027-01-02)
- [-] R-12 OTH.PebbleMultiplier: test the multiplier on car milestones in the game: accepted as not verified (the user's word, 2027-01-02)
- [-] R-13 OTH.PebbleMultiplier: test the multiplier across a save migration: accepted as not verified (the user's word, 2027-01-02)
- [-] R-14 Salochi Core: 11 game members it uses changed in the 2026-12-17 update (journal 2026-12-19-missing-members-tool): no use without its cars, dropped with R-10 (the user's word, 2027-01-02)
- [-] R-22 OTH.ModSettings: share settings between the two players (R-6's design): not worth it for the two players (the user's word, 2027-01-01)

## Released

### v0.3.0 (2027-01-02, tag `v0.3.0`)

- [x] R-8 Rework Performance Fixes: first what the game now does by itself and what the mod still brings, then the spec (moved from v0.4.0 on the user's word, 2026-12-28); written as OTH.PerformanceTuning and measured (journal 2026-12-28-r8-performance-fixes); accepted by the user without a play test while driving (2026-12-31)
- [x] R-17 OTH.GarageStatistics: now that the card reproduces OTHCarStats', decide whether its design suits the two players, and rework it where it does not, to make the mod our own (the user's word, 2026-12-20)
- [x] R-19 Unit tests for the Python tools (`tools/game.py`, `tools/codriver.py`): the expected log lines, the reply parsing, run in the check (R-7's review, journal 2026-12-19-r7-othcarstats, E.11; journal 2026-12-31-r19-tool-tests)
- [x] R-27 `tools/game.py`: say when the process that holds Steam ended during a run, which can let the save of the run reach Steam Cloud until the player's is put back (journal 2026-12-23-r25-steam-cloud, "Not verified"; journal 2027-01-01-r27-hold-ended)
- [x] R-28 `tools/codriver.py` and `tools/game.py`: a command nobody took is withdrawn at the timeout, and the mods get their names back even when putting their settings back fails (found by R-19's review; journal 2026-12-31-r28-tool-leftovers)
- [x] R-30 A launcher, in Rust with Tauri, that installs and updates our mods in the game folder, on Windows, Linux and the Steam Deck: it shows the installed and the latest version of each mod released here and of MelonBridge, and offers the updates; no third-party mod
  - [x] R-30.1 BepInEx and one of our mods tried on the Steam Deck, with the game's native Linux version, then through Proton (journal 2027-01-01-r30-steam-deck-trial)
  - [x] R-30.5 BepInEx be.794 on Windows, with all our mods and MelonBridge: it runs them as be.788 does, so one build for every system (ADR-027, journal 2027-01-01-r30-5-bepinex-794-windows)
  - [x] R-30.2 A manifest in each release: the version and the SHA-256 of each DLL, and the tested BepInEx build; MelonBridge's releases carry their own (ADR-028, `tools/ReleaseManifest`); the first one is published with v0.3.0
  - [x] R-30.3 The launcher, in its own repository, `oth-launcher`: finds the game and which of the two versions runs, installs BepInEx at the tested build, then the mods; on Linux, a button copies the Steam launch option to set by hand, and writing Steam's settings (launch option, Proton choice) is a second way, off until the player turns it on (the user's word, 2027-01-01); works on the Steam Deck, native version, up to the game with our mods (2027-01-01); left: the launcher's first public version
  - [x] R-30.6 The launcher sees a newer BepInEx, offers to install it, and can go back to the build installed just before
  - [x] R-30.4 The launcher updates itself (oth-launcher, its ADR-004)
- [x] R-31 OTH.ModSettings: a "Mods" button in the pause menu, which the pad reaches, for who forgot the panel's key (the user's word, 2027-01-02)

### v0.2.1 (2026-12-23, tag `v0.2.1`)

- [x] R-25 `tools/game.py`: a run no longer leaves a test state of the save on Steam Cloud, which made Steam report a conflict; ADR-025, which corrects ADR-015 on that point (journal 2026-12-23-r25-steam-cloud)
- [x] R-21 OTH.ModSettings: search, favorites, and a view of the settings that differ from their default (R-6's design; ADR-026, journal 2026-12-23-r21-search-favorites)
- [x] R-26 The release build maps the repository's folder out of the DLLs by itself (`PathMap`), typed by hand for v0.2.0 (journal 2026-12-23-v0.2.1-release, E.1)

### v0.2.0 (2026-12-23, tag `v0.2.0`)

- [x] R-6 Rework ModConfigurator as OTH.ModSettings, and move OTH.PebbleMultiplier's row there (ADR-007): the spec is written and the design settled (journal 2026-12-22-r6-modconfigurator); plan: plans/r6-modsettings.md; PR #8
- [x] R-23 Our mods get a display name without the "OTH." prefix, such as "Garage Statistics" for OTH.GarageStatistics: it reads better in the settings panel (the user's word, 2026-12-22); PR #8
- [x] R-20 A run of `tools/game.py` puts the save back, from a backup proven first; 30 states of the save kept, with a copy on a second disk (R-7's review; its case met on 2026-12-22, when a series of runs pushed out the save of before it; ADR-023, journal 2026-12-22-r20-save-backups): PR #8

### v0.1.0 (2026-12-20, tag `v0.1.0`)

- [x] R-1 Repository bootstrap: docs, check, CI
- [x] R-2 Move OTH.PebbleMultiplier into this repository, with its history, and archive its old repository
- [x] R-3 A tool that lists every game member a mod DLL references and is missing from the installed game
- [x] R-15 Apply the direction of 2026-12-19 to the docs: ADR-001 amended, a clean-room ADR superseding ADR-004, the test mod's ADR, README, `CLAUDE.md`, the roadmap's sections per release (journal 2026-12-19-direction)
- [x] R-4 Inventory of the installed mods: source, author, version, state, rework, license (`docs/inventory.md`)
- [x] R-16 The game launched by `tools/game.py` stays invisible to the user: it runs on a Win32 desktop of its own, with no window, no focus change and nothing in front on the user's (ADR-015 amends ADR-013; journal 2026-12-20-r16-invisible-game). Validated by the user, who saw nothing of the runs (2026-12-20); shipped with R-7's PR
- [x] R-18 OTH.CoDriver: a `pad` command, a virtual gamepad the game's Input System reads, so the pad checks (OTH.GarageStatistics's buttons, tap and hold, hints) run without the user (the user's word, 2026-12-20). Done as R-7's E.10a, Xbox and PlayStation pads (ADR-017, `tests/e2e/e10a-pad.cmd`, 2026-12-20); shipped with R-7's PR
- [x] R-7 Rework OTHCarStats from a clean-room spec, with the test mod's base (ADR-010, ADR-011): OTH.GarageStatistics and OTH.CoDriver (journal 2026-12-19-r7-othcarstats; its "not verified" points are settled at R-9)
- [x] R-9 The first release: the install note, the GitHub release, the repository made public (ADR-009; journal 2026-12-20-r9-release)
