# ADR-024 — The game's menu actions are off under the settings panel, which hears copies of them

**Date**: 2026-12-22 · **Status**: accepted · **Amends**: ADR-019 (the pushed UI map alone, and the game's event system driving the panel)

ADR-019 pushes the game's UI input map while the panel is open, so the driving controls are off. A screen of the game that itself uses that map keeps listening: in the lobby, whose A starts the drive, the panel's A opened the map behind it (`tests/e2e/r6-e11-prompts.cmd`, 2026-12-22). `CanPop` only guards the states that B closes.

## Decision

- While the panel is open, each enabled action of the game's UI map is disabled, and enabled again just before the pushed map is taken back.
- The game enables them again when the input device changes, during the very press that changes it: F9 being on the keyboard, the first press on the pad still opened the map when they were only turned off at each frame. A postfix on `GameInput.ActivateMapActions` turns them off at once. Without that hook a warning says so, and each frame still does it.
- The panel reads copies of `Navigate`, `Submit` and `Cancel`, made when it opens, so they keep the player's bindings.

## Rejected alternatives

- Unsubscribing the lobby alone (`StateLobbyMenu.UnsubscribeFromInputActions`): every other screen that listens to the UI map would need the same, and one a game update adds would be missed.
- Marking every input event handled, as while a key is waited for (`InputTap`): the panel would have to read all its input from the raw events, and the game would no longer see which device is used, which the hints follow.
