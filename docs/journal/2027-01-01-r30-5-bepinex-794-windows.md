# 2027-01-01 — R-30.5 BepInEx be.794 on Windows

Does be.794, the only build that runs on the game's native Linux version, run all our mods and MelonBridge on Windows? It does: ADR-027. Every run was `tools/game.py run` on the developer's PC, game build 26.12.22_4754739, with the players' mods: the four we ship, OTH.CoDriver, MelonBridge 0.1.0 with seven MelonLoader mods, and OTH Mod Manager 1.5.3.

## The swap

- be.794's zip extracted over the be.788 install, as a player would do it, the interop left in place: BepInEx logged `Detected outdated interop assemblies, will regenerate them now` and did it by itself. The game answered 43 s after the start, against 5 s at the next ones.
- Doorstop goes from 4.5.0 to 4.6.0; `doorstop_config.ini` and `dotnet/` are the same files in both zips.
- Going back works too: the folders `BepInEx/core`, `interop`, `cache` and `unity-libs`, `dotnet/` and the files of Doorstop put back from a copy, then be.788 ran at once, with no generation.
- The missing members tool gives the same report on both interops: the 12 members the game's own update removed, in OTH Mod Manager and ModConfigurator.

## The runs

| BepInEx | Mods built against | Command files | Result |
|---------|--------------------|---------------|--------|
| be.788 | be.788 | `r6-e5-panel`, `e10-marker`, `r8-e3-live` | pass |
| be.794 | be.788 | the same, and `r6-e5-play` | pass |
| be.794 | be.794 | `r6-e4-settings`, `e10a-pad`, `e7-parts`, `e8-compare`, `e9-driving`, `r6-e6-editing`, `r6-e10-live`, `r6-e10-own-mods`, `r6-e7-kept-input`, `r8-e3-reload`, `r6-e7-keys` | pass |
| be.794 | be.794 | `r6-e8-1-off`, `r6-e8-2-on`, `r6-e8-3-back` | pass, after a correction of the first two (below) |
| be.788 | be.794 | `r6-e5-panel`, `e10-marker`, `r8-e3-live` | pass |
| be.794 | be.794 | the same | pass |

- On 2027-01-01 be.788 ran only the three files of its rows; the others passed on it when their subjects were done.
- No warning and no error in any log on be.794 that be.788's three runs do not give, save the test mod's own on the failed file.
- Dynamic Weather's native hook, which MelonBridge places through BepInEx's `dobby.dll`, installs: `Weather network: hook installed`.
- `r6-e8-1-off.cmd` first failed on be.794: it presses lines of the mods list by their number, and its replies show a list that changed since it was written (Wet World and Performance Fixes are off, Performance Tuning is there). It was not run on be.788; with its counts corrected alone, it passes on be.794. Its counts and those of `r6-e8-2-on.cmd` follow the mods of today.
- `r6-e9-1-on`, `r6-e9-2-names`, `v020-advanced` and `v020-english` were stale for the same reason (found by the review, by reading; not run before their correction). Corrected after the merge, all four pass on be.794. The first two turn Performance Fixes and Wet World on for the run, to keep reading their pages; the last two no longer visit them, so no file shows these two mods' English names nor their advanced settings any more.

## Measured

Same mods (built against be.794), back to back, be.788 then be.794; the last column is the first run of the day on each build, with the mods built against be.788.

| Hot path | be.788 | be.794 | first runs, be.788 / be.794 |
|----------|--------|--------|------------------------------|
| Garage Statistics, first menu visit, mean / worst | 0.123 / 41.7 ms | 0.118 / 39.9 ms | 0.116 / 0.118 ms |
| Mod Settings, panel open, mean / worst | 0.429 / 95.3 ms | 0.411 / 90.6 ms | 1.752 / 0.429 ms |
| Performance Tuning, `Update`, mean / worst | 0.004 / 4.6 ms | 0.004 / 4.4 ms | not measured |
| Performance Tuning, upscaler hook, mean / worst | 0.003 / 6.3 ms | 0.003 / 5.1 ms | not measured |

The 1.752 ms is the first start of the session, with one frame of 457 ms; the later run on the same build gave 0.429 ms.

## Not verified

- A long drive, multiplayer, and a session with one player on each build.
- A pebble gain on be.794: Pebble Multiplier's patch loads and its setting is read and changed, but no gain was played. Its Harmony prefix is of the kind the garage card and the upscaler hook use, which ran.
- The mods turned off on the players' machines, save QuickShift, Performance Fixes and Wet World, which load. Over the Hill Unlimited 0.4.5 disables itself, as it did on be.788 (journal 2026-12-22-r6-modconfigurator).
- be.794's first start on a game folder that never had BepInEx.
