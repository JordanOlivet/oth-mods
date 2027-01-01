# 2026-12-31 — R-28 What the tools leave behind

No plan: two small fixes in the development tools, found by R-19's review (journal 2026-12-31-r19-tool-tests, D.1 and D.2), on the user's go of 2026-12-31.

## Done

- `tools/codriver.py`: a file nobody took is withdrawn when the shorter of the two waits ends, the take deadline or the timeout, with exit code 2. Before, `--timeout 5` with no game left the file in the inbox, and the next game started by hand ran it.
- `tools/game.py run`: the mods' DLL names are put back even when putting their settings back fails, and the error still ends the tool. `restore_settings` makes a folder deleted during the run again.
- Found by the review of 2027-01-01, there before this subject, and fixed with it:
  - A settings file that cannot be written no longer keeps the ones after it from being put back: the error comes at the end, and names the files and the backup.
  - A command file the game takes just as it is withdrawn is waited for, where the tool said "not taken" while the game ran it. One the game holds open at that moment is withdrawn at the next poll, where the error ended the tool. Both hold when the timeout is longer than the take deadline (10 s); with a shorter one, the two waits end together and the tool says "timed out", exit code 1, the inbox left empty all the same.
  - A command file is withdrawn when `codriver.py` is interrupted (Ctrl+C). One that cannot be withdrawn is named in a warning.

## Verified

- Eight unit tests, each seen failing before its fix. `python -m unittest discover -s tests/tools`: 110 tests pass on Windows.
- `tools/codriver.py --timeout 2 -c state` on an empty game folder: "not taken after 2 s", exit code 2, the inbox empty. With another process holding the file open to the end: "timed out", exit code 1, and the warning names the file left.
- In the game, on 2027-01-01: `uv run tools/game.py run tests/e2e/e9-driving.cmd` passes in 60 s, its 49 commands answered ok and its 5 log lines found; the inbox is empty after it, and the save, the settings and the DLL names are put back.
- The check, on top of R-19, on 2027-01-01: 8 steps pass.

## Not verified

- In the game: a command withdrawn, or settings that cannot be put back. Only the unit tests and the made-up game folder reach them.
- A file the game has read but not deleted yet when `codriver.py` withdraws it: the game runs its commands, and the tool says "not taken". The mod deletes the file right after reading it, so the moment is too short to be worth a change of the channel (ADR-011).
