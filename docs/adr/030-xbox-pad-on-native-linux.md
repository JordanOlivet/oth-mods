# ADR-030 — On the native Linux game, the virtual Xbox pad takes the layout `XInputController`

**Date**: 2027-01-02 · **Status**: accepted · **Amends**: ADR-017 (the Xbox pad's layout)

ADR-017 gives the virtual Xbox pad the layout `XInputControllerWindows`. The game's native Linux version does not have it ("Cannot find control layout"), so no `pad` command ran there on an Xbox pad, the default one (R-33).

## Decision

- The Xbox pad's layout is `XInputControllerWindows` where the process runs on Windows, Proton included, and `XInputController` elsewhere: the layout the first one builds on, which the native version has. The PlayStation pad keeps `DualShock4GamepadHID` everywhere.
- The plugin reads the system once, at its start (`OperatingSystem.IsWindows`), and gives it to the runner, so both cases are tested without the game.

## Found in the native game (Steam Deck, 2027-01-02)

- Both pads are added, and their presses are read: on the Xbox pad, down moves the main menu's selection; on both, B or circle closes the settings menu. The PlayStation pad's d-pad was not pressed: CoDriver cannot, on Windows either. The game's own hints take the family of the pad when a menu opens, A and B then cross and circle; they stay as they are when the pad is swapped with the menu open. OTH.ModSettings's panel opens from its button, closes, and shows both families.
- In an open menu, the first A or cross after `pad device` does nothing, and the next one acts. The Windows version does the same with the same file, so it is not the layout: press a second time, or swap the pad before the menu opens.
- The Deck's own pad, through Steam, is a plain `Gamepad` ("Valve Software", "Steam Virtual Gamepad"), not an `XInputController`: the virtual pad does not have a real one's type there, as it does on Windows. OTH.GarageStatistics and OTH.ModSettings read both as Xbox, since they look for a PlayStation type only.

## Rejected alternatives

- `XInputController` on Windows too: one layout for every system, but no longer the type a real Xbox pad has there, which ADR-017 wanted.
- `Gamepad` on Linux, the type of the Deck's own pad: it names no family, ADR-017's reason against it.
- Trying the Windows layout and falling back when it is missing: the same result, with a failure to hide.
