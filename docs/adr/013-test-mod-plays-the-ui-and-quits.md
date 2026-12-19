# ADR-013 — The test mod clicks the game's UI and quits the game, and a tool launches it, so a check runs without the user

**Date**: 2026-12-19 · **Status**: accepted · **Amends**: ADR-011 (its base without input injection or `quit`, and its play test by the user for every in-game step)

ADR-011's base reads the game and captures it, while the user plays the navigation and the keys. Every in-game step of a rework then waits for the user, even one whose result is a log line or a value no eye has to judge. The user asked on 2026-12-19 that such a check run without them (journal 2026-12-19-r7-othcarstats, E.5a).

## Decision

- OTH.CoDriver gets `click <object name>`: it finds the active object of that name, as `ui` does, and plays a click on it through Unity's `EventSystem`: the pointer click handler, or the submit handler when the object has no pointer click handler. The click fails when the object is missing, inactive, or a selectable that is not interactable.
- OTH.CoDriver gets `quit`: it answers, then asks the game to quit at the next frame.
- `tools/game.py` launches the game through Steam and waits until OTH.CoDriver answers, stops it with `quit` (and kills the process when it does not end), and runs a command file between the two, checking the log lines the file expects. Before each launch it backs up the user's saves and settings, so a run that breaks them can be rolled back.
- A check that needs no human eye (a log line, a value, the presence of an object) runs this way, without the user. The user still judges what only an eye can (the look of a card, a capture), plays what the mod cannot drive (a gamepad), and plays a control pass before each release (ADR-011).

## Rejected alternatives

- Input from the operating system (moving the mouse, `SendInput`): it needs the window focused and screen coordinates, breaks when the layout or the resolution changes, and takes the user's mouse.
- Calling the game's methods to reach a screen (opening the mechanic menu from code): it skips the path a player takes, so a mod hooked on that path would not be tested on it.
- Waiting on OTH.CoDriver's load line in `LogOutput.log` to know the game is ready: BepInEx writes that file in batches (`InstantFlushing = false`), so the line can lag; a `state` reply proves the mod reads its inbox.
