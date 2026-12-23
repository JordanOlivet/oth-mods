# 2026-12-23 — R-25 Steam Cloud no longer gets a run's save

## Plan

Status: validated by the user on 2026-12-23 ("go", on the plan and its three decisions: a process that holds Steam, R-25 in v0.2.1 before R-21, the skill's note pushed to `main` first).

- E.1 A trial, not committed: a throwaway process that tells Steam it is the game, around one run. If it fails, stop and propose a second sync after the put-back.
- E.2 `tools/steam_hold.py`, used by `run`, `launch`, `stop`, `restore` and `keep`; no hold, no game.
- E.3 The docs: ADR-025, this journal, the status, the roadmap.

Test level: unit for the order of the steps and the length of the hold; end to end for Steam, whose logs are the evidence. Risk: a trial that fails uploads the run's save once more, the local one being backed up first.

## Found

- Steam lists the processes it follows for a game in `gameprocess_log.txt`, and syncs (`AC Exit` in `cloud_log.txt`) in the second it drops the game from its running list, once the last of them ended. In that log 129 exits of six other games had processes ending at different times, and none was dropped before its last one; a seventh game's trace is ambiguous.
- A process Steam did not start is followed as soon as it calls `SteamAPI_InitFlat` with the game's number in its environment.
- The two conflicts of the log were created as a run of `game.py` closed (2026-12-22 23:36, 2026-12-23 00:07). Their exact condition is still not known.
- The cloud held a run's save since the release's last check (18:09). The first trial, the hold alone, had Steam upload the player's (18:51:41).

## Done

`tools/steam_hold.py`, and its calls in `tools/game.py` (ADR-025). The review found five points, all handled: the hold no longer reads the marker once it knows the game, since a read at the wrong instant made its deletion fail; a marker that cannot be read no longer ends it; the second hold starts before the put-back, not after; none starts when no game did; this file was missing. A second review, of the fixes, found that a Ctrl+C at the second hold skipped the put-back: fixed, with a test. That fix came after the runs below; `launch` then `stop` was run once more on it.

## Verified

- Unit tests in `tests/tools`: 49, 15 of them new. Each guard was seen failing: 12 bugs planted one at a time, all caught, one of them by a test that never ends.
- In the game, on Steam's logs, the save's SHA-1 in `remotecache.vdf` equal to the player's after each:
  - the trial: the game closed and the save was put back at 18:52:50, the sync started at 18:52:57, after the hold was released;
  - `launch` then `stop`: one sync, at 19:01:54, after the put-back, with nothing to upload;
  - a game killed after `launch`: Steam let go at 19:03:12, about 60 s later; `restore` then had it sync again (19:03:23), with nothing to upload;
  - `run` of two files, one of which writes to the save: a single sync for the two, at 19:04:49, after the second put-back, with nothing to upload.
- A first series, on the code before the review, failed on its second file, `e3-codriver-base.cmd`, which waits for a player to open a menu: a wrong choice of file, not a defect.
- The user saw command prompts open during these runs. The hold was started with no console (`DETACHED_PROCESS`), and the real Python that `uv`'s `python.exe` starts then opened a Windows Terminal window. Started with a console without a window (`CREATE_NO_WINDOW`), it opens none: measured on the two flags, by a test seen failing on the first, and on a real `launch` then `stop` watched for any new window (19:14). `tools/desktop_observer.py` would not have seen it: it looks for the windows of the game and of Steam only.
- Not verified: a conflict that would have happened without the hold (none was provoked); a cut run that had changed the save, then its upload and `restore`; a hold that ends during the run, which lets the run's save reach the cloud until the second hold replaces it; Steam closed or its DLL missing during a real run (unit tests only).

## Closed

Merged on 2026-12-23 by PR #11, on the user's word: `bb27839` (the hold), `acbb373` (the docs), `5b5b4b4` (no window). A third review, of the Ctrl+C and the window fixes, found no defect. A Ctrl+C typed at the keyboard during a run was not tried: only the simulated one is tested.
