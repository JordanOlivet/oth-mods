# ADR-019 — The settings panel is a canvas of our own, pushed on the game's input map

**Date**: 2026-12-22 · **Status**: accepted

OTH.ModSettings shows the mods' settings in the game. The mod it reworks transformed the game's HUD settings page, so each row the game adds to that page shows among the mods' settings (spec 15.3), and its button hung on one named member that a game update removed.

## Decision

- The panel is a canvas of ours, kept through scene changes, drawn in the game's fonts and colors, with plain Unity `Selectable`s and explicit navigation.
- While it is open it pushes the game's own UI input map (`GameInput.PushMap(GameInput.Map.UI)`), and gives back the returned id with `PopMap`. The game's event system then drives the panel with the keyboard, the mouse and the pad, and the driving controls are off. The game is not paused.
- When the state under it can be closed with B or Escape, its `StateUIPoppableState.CanPop` is false while the panel is open and put back 0.3 s after it closes, so one press closes one thing.
- The "Mods" button of the game's settings menu is a copy of one of its buttons, placed last among its siblings: no other button is named.
- The pause menu has one too (R-31, 2027-01-02), for who forgot the key: a copy of its "Settings" button, the one member named, placed right after it.
- Without these buttons (a game update), the opening key still opens the panel, and a warning says what failed.

## Rejected alternatives

- Transforming a page of the game: the page's own logic runs underneath, and the game's changes to it show up among ours.
- Unity's IMGUI, as BepInEx's ConfigurationManager: its window stays empty in this game (ADR-007), and it has no pad navigation.
- Blocking the car by disabling its component or pausing: the pushed map does it with the game's own mechanism, multiplayer included.
