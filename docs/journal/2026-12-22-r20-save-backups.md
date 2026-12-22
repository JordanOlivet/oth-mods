# 2026-12-22 — R-20 The save put back after a run

Done at the user's word before R-6's E.11, in the same PR. Commit `43fd603`, merged on 2026-12-23 by PR #8.

## Found

- The 10 backups of the save all dated from 22:29 to 22:40 that evening, each taken after earlier runs of the same series: the save of before the series was gone from the folder. One copy survived, made at 19:03 by the trial of R-6 in its scratch folder; it is now in `%LOCALAPPDATA%/oth-mods/save-kept`, which nothing prunes, and on the second disk.
- That copy against the save of 22:41, `Player1.json` field by field: the date last played, the area's time and weather, and two completion rates of the header differ. The player's progress is intact.
- A backup is 95.2 MB, 94.9 of them the animals' photos. 30 of them take 3 GB at most.
- A game launched outside Steam does not sync its cloud save (journal 2026-12-20-r16-invisible-game).

## Decided with the user

- A proven backup before, the save put back after, a cut run blocks the next, no duplicate, 30 kept: ADR-023.
- A second copy on another physical disk.
- The player's own sessions, which nothing here covers, are a subject apart, to be added to the roadmap.

## Done

`tools/save_backup.py` holds the logic, `tools/game.py` calls it; `restore` and `keep` are new. Unit tests in `tests/tools`, a new step of the check. This does part of R-19: the backup's rotation is tested, the expected log lines and the reply parsing are not.

## Verified

- The review, before the tool had started the game once, found eight defects, five of them reproduced on made-up folders: `restore` took any zip and could empty the save, the rotation could remove the backup just made after the clock was set back, `launch` and `stop` pushed out the history, `stop` left the run's save after a kill, two tools at once forgot a pending run; and from reading, no flush to the disk, nothing kept of what a run left, the player's own game quit by `stop`. All are fixed, with a test each but the flush and the lock.
- A second review, of the fixes alone, found no way left to lose the save on the disk without a copy, and three defects, fixed: `stop` quit a game that was the player's when no run was pending, an empty marker after a cut blocked every action, a file name changed by its case alone was deleted.
- Unit tests in `tests/tools`: 34, the ones of `game.py` on Windows only. 43 bugs planted one at a time, all caught, one of them after a test was completed. The marker written whole has no test: nothing cuts the process there.
- In the game, 32 starts on 2026-12-22 between 23:26 and 23:45: after the first run, the first series of 13 files and the last one, the save, the mods' DLLs and their settings were compared by hash with before; the save never differed. After the last series, three settings files kept a new first line, the mod's display name: `launch` and `stop` do not put the settings back, only `run` does. They were put back by hand.
- A game killed right after `launch`: `stop` found the save as before the run and cleared the marker. `launch` then `stop` put the save back.
- Not verified in the game: a cut run that had changed the save, then `restore` and `keep` (unit tests only); a second disk missing for real. Not known: whether Steam Cloud, which syncs `Saves` when Steam starts the game, ever sees a run's state; the game started here is not started by Steam.
- Left: a folder of the save renamed by its case alone stops the put-back with an error, nothing being lost; a save file made read-only stops the put-back with an error, the run staying pending.
