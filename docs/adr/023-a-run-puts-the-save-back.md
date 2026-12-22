# ADR-023 — A run of the game backs the save up, proves the backup, and puts the save back once the game closed

**Date**: 2026-12-22 · **Status**: accepted · **Amends**: ADR-013 (its backup before each launch, for a roll back by hand)

`tools/game.py` zipped the save before each launch and kept the 10 newest zips. Reaching play or a menu writes to the profile, and a run did not put it back. On 2026-12-22 a series of runs went past ten: the 10 zips left all dated from the same evening, each taken after earlier runs, and the save of before the series survived only as a copy in a temporary folder. Compared with it, the player's progress was intact.

## Decision

- Before the game starts, the save (`Saves`, `Settings` and `LocalLiveries` of each Steam account) is zipped, and the zip is read back and compared with the save, file by file. A backup that differs stops the launch.
- Once the game closed, the save is put back: changed and deleted files from the zip, files made by the run removed, the result compared again. What the run left is zipped first, in a `replaced` folder of its own that keeps 10, so runs never push out the history. A run of several files does it after each start of the game. `launch` leaves the game running, so `stop` does it.
- From the backup until the save is put back, `run-in-progress.txt` names the zip and the game's process; `stop` refuses a game that is another process, which is the player's. When it is still there at the next launch, the last run was cut: nothing starts until `game.py restore` or `game.py keep` is run, since the player may have played in between. Both back up the save as it is first. One `game.py` works at a time, by a lock Windows frees with the process.
- `restore` takes a zip only when it can be read whole and holds files of a save alone. It works on a lost save, and leaves alone an account or a folder the zip does not hold.
- A save equal to the newest backup is not zipped again. The 30 newest zips are kept, so they are 30 states of the save, not 30 runs.
- Each zip is copied to a second folder, on another disk, named in `%LOCALAPPDATA%/oth-mods/second-backup-folder.txt` (a machine value, not in the repository). When that folder cannot be written, a warning says so and the run goes on.
- The logic is in `tools/save_backup.py`, on folders it is given, with unit tests the check runs (`tests/tools`).

## Consequences

- A run no longer leaves a trace in the save, so a check on what the game saved reads it before the game closes, or in a zip taken by hand.
- The player's own sessions are not covered: nothing here runs when they start the game.

## Rejected alternatives

- Keeping the first zip of each day besides the 10 newest (R-20 as first written): the save would still drift with each run, and rolling back would stay a manual step.
- Running the game on a save folder of its own: the best isolation, but the game's paths would have to be redirected by a patch, not tried, that each game update could break.
