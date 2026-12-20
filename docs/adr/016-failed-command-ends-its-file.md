# ADR-016 — A failed command of the test mod ends its file

**Date**: 2026-12-20 · **Status**: accepted · **Amends**: ADR-011 (every command of a file is run), ADR-013 (a check without the user stays out of the save)

ADR-011 runs every command of a file and answers each, a failed one included, so a script sees every failure at once. At E.7 of R-7 that was the wrong default for a file that presses a key which writes to the user's save: one arrow key moved the highlight one row further than expected, and the Enter after it equipped the wrong parts (journal 2026-12-19-r7-othcarstats, E.7). A `wait until` naming the expected highlight would have failed, and the Enter would still have run. The save was rolled back from `game.py`'s backup. The user decided on 2026-12-20 that a failed command ends its file.

## Decision

- When a command of a file answers `ok: false`, the commands after it in that file are not run. Each still answers at once, so a file keeps one reply per command (ADR-011): `ok: false`, `skipped: true`, and the error `not run: line <n> failed`, `<n>` being the failed command's line.
- A file is the unit: the files read after it run as usual, a file of the same name sent again included. `tools/game.py stop` sends its `quit` in a file of its own, so a failed run still closes the game.
- A guard is a command that fails when the game is not where the file expects it, most often a `wait until` on the highlighted item. A command file may press a key that writes to the save (an equip, a purchase) when a guard stands right before it, and when it puts the save back as it found it (equip the part that was there). `launch`'s backup stays the rollback for a run that goes wrong anyway (ADR-013).
- `tools/codriver.py` counts the commands not run apart from the failed ones in its summary, and its exit code stays 1.

## Rejected alternatives

- A command that turns fail-fast on (`stop-on-fail`), or a `guard` verb: a file that forgets it is the exposed one. No committed file relied on going on after a failure; a failure in the middle of a path already left the commands after it acting on the wrong screen.
- Skipped commands that do not answer: `tools/codriver.py` waits for one reply per command, and would wait to its timeout.
- Keys that write to the save left out of every committed file: the refresh after a part change (F14 of the OTHCarStats spec) could then only be checked by hand.
