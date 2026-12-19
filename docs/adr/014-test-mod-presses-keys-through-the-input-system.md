# ADR-014 — The test mod presses keyboard keys through Unity's Input System

**Date**: 2026-12-20 · **Status**: accepted · **Amends**: ADR-013 (its `click`, the only way it had to act on the game)

ADR-013's `click` plays a click on an object of the game's UI. Some steps of the game have no object to click: the lobby opens the garage with a key (F on the keyboard, Y on the pad), and its "Garage" hint is a label with no click handler. A check that needs the garage could not run without the user (journal 2026-12-19-r7-othcarstats, E.5a). The user chose on 2026-12-19 to press the key in the game's input.

## Decision

- OTH.CoDriver gets `key <name>`: it presses the keyboard key of that name (a name of the Input System's `Key` enumeration, `F`, `Enter`, `Escape`), holds it 0.1 s and at least one frame, then releases it, and answers after the release. The press and the release are state events queued in Unity's Input System: each copies the keyboard's current state and changes that one key through the Input System's own code (`StateEvent.From`, `InputControlExtensions.WriteValueFromObjectIntoEvent`, `InputSystem.QueueEvent`). The game's own bindings then read the key as a player's.
- The key fails when the name is not a key, the game has no keyboard, or its keyboard is disabled (the Input System would drop the events). The game unfocused, behind the user's window, kept its keyboard enabled (2026-12-20).

## Rejected alternatives

- Calling the screen's method (`StateLobbyMenu.GarageButtonPressed()`): it skips the binding a player goes through, which ADR-013 already rejected for reaching a screen.
- Input from the operating system (`SendInput`, a window message): it needs the window focused and takes the user's keyboard, as ADR-013 found for the mouse.
- The Input System's generic calls (`InputSystem.QueueStateEvent<KeyboardState>`, `InputState.Change<TState>`): through the IL2CPP interop a generic method over a struct needs its instantiation compiled into the game, which nothing guarantees; the non-generic calls above need none.
