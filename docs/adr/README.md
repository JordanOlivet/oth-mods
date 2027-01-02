# Architecture Decision Records

One file per structuring decision, `NNN-title.md`. This index has one line per decision. Decisions are **binding**. A decision file is never rewritten: a new decision amends or supersedes it, and this index marks the old one.

- **Status** here says whether a decision still holds: `active`, or `superseded by NNN`. "amended by" names the later decisions that change a part of it: read them with it.
- The status line inside a file is the one it was written with.
- A file is one line per paragraph and per list item, with no hard wrap.
- To add a decision: take the next free number on your branch, write the file, add its line here, and mark the decisions it amends or supersedes. The check fails when two files share a number; the branch merged second renumbers its own at the rebase.


| ADR | Decision | Date | Status |
|-----|----------|------|--------|
| [001](001-one-repository-for-every-mod.md) | One repository for every maintained mod, each a native BepInEx plugin, shipped as one pack | 2026-12-19 | active, amended by 009 |
| [002](002-platform-and-build.md) | C# on net6.0, BepInEx 6 be.788 from NuGet, game types found by name, no game file in the repository | 2026-12-19 | active, amended by 007, 012, 027 |
| [003](003-check-and-static-analysis.md) | The check: one Python script, .NET analyzers as errors, ruff, unit tests | 2026-12-19 | active |
| [004](004-rewrite-from-behavior.md) | Rewrite a third-party mod from its behavior, never from its code | 2026-12-19 | superseded by 010 |
| [005](005-multiply-at-inventory-add.md) | OTH.PebbleMultiplier: multiply pebbles where the game adds them to the inventory, during play only | 2026-12-04 | active, amended by 006 |
| [006](006-live-configuration.md) | OTH.PebbleMultiplier: apply a change of the multiplier while the game runs, by watching the configuration file | 2026-12-04 | active, amended by 007 |
| [007](007-oth-mod-manager-menu.md) | OTH.PebbleMultiplier: offer the multiplier in OTH Mod Manager's menu, compiled against a stub of its API | 2026-12-04 | superseded by 022 |
| [008](008-missing-members-tool.md) | Find what a game update broke with a C# tool reading the mods' metadata with Mono.Cecil | 2026-12-19 | active |
| [009](009-one-release-per-rework.md) | No pack: one GitHub release per rework, with the DLLs built here and an install note linking the third-party mods still used | 2026-12-19 | active, amended by 028 |
| [010](010-clean-room-rework.md) | Rework a third-party mod in a clean room: a reading agent writes a spec from its code, a session that never saw the code implements it | 2026-12-19 | active, amended by 018 |
| [011](011-test-mod-file-channel.md) | A test mod of our own drives the game from command files, as Rehearsal does | 2026-12-19 | active, amended by 013 and 016 |
| [012](012-compile-against-the-game-interop.md) | Compile a mod's game layer against the installed game's interop assemblies, and leave it out where they are absent | 2026-12-19 | active |
| [013](013-test-mod-plays-the-ui-and-quits.md) | The test mod clicks the game's UI and quits the game, and a tool launches it, so a check runs without the user | 2026-12-19 | active, amended by 014, 015, 016, 017 and 023 |
| [014](014-test-mod-presses-keys-through-the-input-system.md) | The test mod presses keyboard keys through Unity's Input System | 2026-12-20 | active, amended by 017 |
| [015](015-game-runs-on-a-desktop-of-its-own.md) | The game the tool launches runs on a Win32 desktop of its own, invisible to the user | 2026-12-20 | active, amended by 025 |
| [016](016-failed-command-ends-its-file.md) | A failed command of the test mod ends its file, so a guard can stand before a key that writes to the save | 2026-12-20 | active |
| [017](017-test-mod-plays-a-virtual-pad.md) | The test mod presses the buttons of a virtual pad, Xbox or PlayStation, it adds to Unity's Input System | 2026-12-20 | active, amended by 030 |
| [018](018-rework-improves-the-original.md) | A rework improves on the original: its design is challenged with the user between the spec and the code | 2026-12-22 | active |
| [019](019-mod-settings-panel.md) | OTH.ModSettings: a panel of our own, pushed on the game's input map | 2026-12-22 | active, amended by 024 |
| [020](020-setting-tags.md) | A mod describes its settings with a tag read by name, without a reference to the menu | 2026-12-22 | active |
| [021](021-completing-file.md) | A file of ours, embedded in the menu, completes what the other mods declare | 2026-12-22 | active |
| [022](022-pebble-row-leaves-oth-mod-manager.md) | OTH.PebbleMultiplier leaves OTH Mod Manager's menu for OTH.ModSettings | 2026-12-22 | active |
| [023](023-a-run-puts-the-save-back.md) | A run of the game backs the save up, proves the backup, and puts the save back once the game closed | 2026-12-22 | active, amended by 025 |
| [024](024-game-menu-actions-off-under-the-panel.md) | The game's menu actions are off under the settings panel, which hears copies of them | 2026-12-22 | active |
| [025](025-steam-is-held-until-the-save-is-back.md) | Steam is held until the save is put back after a run, so its cloud never gets the run's save | 2026-12-23 | active |
| [026](026-favorites-in-the-menus-own-file.md) | OTH.ModSettings: the favorites are one hidden entry of the menu's own configuration file, each as mod/section/key | 2026-12-23 | active |
| [027](027-bepinex-be-794-everywhere.md) | BepInEx be.794 on every system, and the mods are built against it | 2027-01-01 | active |
| [028](028-release-manifest.md) | A manifest.json in each release, one per repository, that the launcher reads: each mod's version, file and SHA-256, and the tested BepInEx build | 2027-01-01 | active, amended by 029 |
| [029](029-manifest-replaced-mods.md) | The manifest says which third-party mods each of ours replaces, so the launcher can turn them off | 2027-01-01 | active |
| [030](030-xbox-pad-on-native-linux.md) | On the native Linux game, the test mod's virtual Xbox pad takes the layout `XInputController` | 2027-01-02 | active |
