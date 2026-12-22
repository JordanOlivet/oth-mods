# 2026-12-22 — R-6 ModConfigurator rework

The second clean-room rework (ADR-010). ModConfigurator 0.9.0 (Probastian, Nexus page 62) shows the mods' settings in the game's own; its Settings tab fails since the 2026-12-17 game update, on `ContextUISettingsMenu.get_InterfaceButton()`, gone.

## Decided with the user (2026-12-22)

- The rework is not a copy: once the spec is read and before any code, the interface, the features and the mechanics are challenged, in a grilling if the user wants one. It holds for every rework (ADR-018).
- D.1: it edits BepInEx's configuration entries, and MelonPreferences while MelonBridge runs the MelonLoader mods.
- D.2: OTH.GarageStatistics gets no reload of its file; a change made through the menu is checked in the game instead.
- D.3: OTH.PebbleMultiplier's row leaves OTH Mod Manager's page, and the `OTH.Core` stub goes with it; an ADR will supersede ADR-007 when the code does it.
- D.4: the rework's name is OTH.ModSettings.

## Steps

1. The spec, `docs/specs/ModConfigurator.md`, by a reading agent; the orchestrating session reads the spec only.
2. The user reads it, the design is challenged (ADR-018), then an implementation plan is validated.
3. The code, by a session that never saw the original, in a worktree.
4. The tests in the game, the review, the PR, then the release v0.2.0.

## Found

- OTH.GarageStatistics reads its entries at each use (`GarageSettings`), so a change of an entry in memory should apply at once; only a hand edit of its file waits for the next start. Read in the code, not verified in the game.
- MelonPreferences still holds the settings of seven active mods: Better Shadows, Dynamic Weather, Fast Travel, Wet World, Elevation, Improved Engine Sounds, Performance Fixes.
- The spec is written (2026-12-22, 11 features). The orchestrating session read the spec and the agent's report only, scanned the spec for code-like text and private details (none), and checked that the decompiled folder is gone. The spec comes from the code and the interop; nothing in it was observed in the game.
- `ContextUISettingsMenu.InterfaceButton` served only to place the "Mods" button last, and `AccessibilityButton` likely took its place; but the original's page is the game's HUD page transformed, and that page gained an odometer row: repairing the button alone would leave it among the mods' settings (spec 15).
