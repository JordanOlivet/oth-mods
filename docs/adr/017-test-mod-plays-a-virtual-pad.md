# ADR-017 — The test mod presses the buttons of a virtual pad it adds to Unity's Input System

**Date**: 2026-12-20 · **Status**: accepted · **Amends**: ADR-013 (what the test mod plays), ADR-014 (keys only)

OTH.GarageStatistics reads a pad (spec 4.10, 4.11): taps and holds on two buttons, and hints in the family of the pad used last. ADR-014's `key` reaches the keyboard only, so those checks needed the user and a real pad (journal 2026-12-19-r7-othcarstats, E.8's pad pass), and the PlayStation hints stayed unseen: the user's pad reads as Xbox. The user decided on 2026-12-20 that the test mod plays a pad itself (R-18), Xbox and PlayStation.

## Decision

- `pad <button> [seconds]` presses a button of a virtual pad, holds it 0.1 s or the seconds given (above 0), releases it, and answers one tick after the release, as `key` does. A button is named as `Gamepad`'s property (`buttonSouth`, `rightStickButton`, `selectButton`, `dpadUp`), the names OTH.GarageStatistics's settings use, not the layout's control names (`select`, `rightStickPress`). Before each press the virtual pad is made the current pad.
- `pad device <xbox|playstation>` adds a virtual pad of that family in place of the one before; the first `pad` press adds an Xbox pad when none was added. The families map to the Input System's layouts `XInputControllerWindows` and `DualShock4GamepadHID`, so the device's type is the one a real pad of that family gets, and a mod that tells the families apart by type sees the right one. The pad is added with the non-generic `InputSystem.AddDevice(layout, name, variants)`; the generic call would need its instantiation compiled into the game (ADR-014). It stays in the game's input until the game quits.
- Presses and releases are ADR-014's state events, through the same code. A press fails when the button has no name in the list, or the virtual pad is disabled or was removed.
- A pad button can write to the save as a key can: South confirms in the game's menus. ADR-016's guard applies; the committed checks press R3 and View only.

## Found in the game (2026-12-20)

- The game takes the virtual pad as a player's: after its first press `GameInput` reports the pad as the device used last, and OTH.GarageStatistics turns its hints to the pad's, with the game's icons. A pad replaced by `pad device` while the mechanic menu was open showed no screen of the game's. The game's own hints at the bottom of the menu stayed in the Xbox set with the PlayStation pad.

## Rejected alternatives

- A real pad, or a virtual one from the operating system (ViGEm): a driver to install, a device the user's own games would see, and input outside the game's process.
- Calling the card's actions directly: it skips the Input System, the tap and hold timing and the device detection a check is there to cover.
- `InputSystem.AddDevice<Gamepad>()`: generic, and a plain `Gamepad` is neither family; its type name would read as Xbox by default only.
