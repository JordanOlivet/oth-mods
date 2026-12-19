# 2026-12-20 — R-16 The game launched by tools/game.py stays invisible to the user

`tools/game.py` (ADR-013) launches the game so a check runs without the user, and each run took their screen while they watched a full screen video. The user's words on 2026-12-20: launching the game alone is what we want, but it must be invisible to them; no fix on the fly that takes the focus back; research first, then a plan they validate before any code.

## Plan

Status: validated by the user on 2026-12-20 ("ok go"), on R-7's branch and in its PR, as recommended: `tools/game.py` exists only there, and E.6 to E.10 need it.

### Goal

A run of `tools/game.py` shows nothing on the user's desktop: no window, no taskbar button, no change of the foreground window, from the launch to the exit, whatever the game does with its window. `ui`, `click`, `key`, `screenshot` and `quit` keep working, and nothing in the user's saved settings changes.

### Approach

- `game.py launch` no longer goes through `steam://rungameid`. It creates a Win32 desktop of its own (`CreateDesktopW`), then starts `over the hill.exe` itself on it (`CreateProcessW`, `STARTUPINFO.lpDesktop`), with Steam's own launch arguments (`-msTessOnce 1`) and `SteamAppId` and `SteamGameId` in its environment so the Steam API does not ask Steam to start the game again. Windows shows one desktop at a time, the input desktop, which alone receives the user's input, and window messages and hooks do not cross from one desktop to another (Microsoft's "Desktops" page): the isolation is the operating system's, not a race the tool has to win. Run B below measured it.
- Everything in `game.py` that looks for the game's window, sends it behind, gives the focus back or reports it goes away (`game_window`, `send_to_back`, `give_focus`, `report_focus`): `c77e68e` is reverted first, in a commit of its own, then the launch is replaced.
- `launch` fails with exit code 2 and a message when Steam is not running (it used to start it through the `steam://` link), and when the process ends by itself in its first seconds (a game that went back through Steam would open on the user's desktop: it is then closed and reported).
- On its success branch `launch` says which desktop the game runs on, and `run` says that no window of the game's process is on the user's desktop (`EnumWindows` sees the caller's desktop only).
- The observer written for this research becomes `tools/desktop_observer.py`: it records every foreground change and every window of the game on the user's desktop during a run. It is the measure of the criterion below.
- OTH.CoDriver is not changed: `Application.runInBackground` stays, for a game the user launched and drives from another window with `tools/codriver.py`.
- ADR-015 amends ADR-013 (its launch through Steam, and its window sent behind): the game `game.py` launches runs on a desktop of its own. `CLAUDE.md` and the `codriver-game-command-files` skill follow.

### Done means

- Over a whole `game.py run tests/e2e/e5a-scale-alone.cmd` under the observer, while the user uses the PC: zero foreground change to a window of the game or of Steam, zero window of the game's process on the user's desktop, the run passed with its expected log line, and a capture that shows the game.
- `launch`, `codriver.py` and `stop` as three separate calls work the same (the tool that created the desktop has exited while the game still runs on it).
- The registry key `HKCU\Software\Funselektor\over the hill` (Unity's `Screenmanager` values) and the `Settings` files are the same before and after.
- The user's word on what they saw and heard during a run.

### Test levels

- Unit: none new. The change is operating system calls in a tool; the command line and the environment it builds are constants.
- End-to-end: the run under the observer above. It is the level that covers the change.

### Risks

- A failure the game shows in a dialog (a crash handler, a BepInEx error box) is invisible on that desktop: `launch` and `run` keep their deadlines, and `stop` kills a game that does not answer.
- Steam's launch arguments are copied into `game.py`: when the publisher changes them, a run differs from the user's game until the constant follows. They are read in `appcache/appinfo/appinfo_62.vdf`, a binary cache whose format Steam does not document.
- Launched outside Steam, the game has no Steam overlay and Steam does not sync its cloud saves around the run. No check depends on either.
- The sound still plays: a desktop does not isolate audio. Not in this plan. The user had muted the game's sound themselves before the runs (their word, 2026-12-20): nothing more is asked.

### Rejected alternatives

- Taking the focus back after the game took it (`c77e68e`, or a loop): it fights the symptom, and Windows refuses it at times (run 1 of 2026-12-20). Refused by the user.
- Starting the executable with a no-activate show state (`STARTUPINFO.wShowWindow`) and `HWND_BOTTOM`: it covers the first `ShowWindow` call only, and three windows take the foreground at a launch (below). Not tried.
- Unity's `-batchmode`: its documentation says the application then "doesn't display anything or accept user input", so captures and the player's path are at risk. Not tried: the desktop passed first.
- Unity's `-parentHWND` (the game embedded in a window we own): that window is still on the user's desktop, and nothing rules out that the game activates it. Not tried.
- Intercepting the game's activation calls from the test mod: it patches the game under test.

## Found (2026-12-20, 00:15 to 00:32)

### Facts of the machine

- Unity 6000.0.75f1, Direct3D 11. `Screenmanager Fullscreen mode` is 2 (a maximized window): 3840x2019 of client area on a 3840x2160 screen.
- Steam starts the game as `over the hill.exe -msTessOnce 1`, child of `steam.exe`: the arguments are the publisher's launch configuration (found in `appcache/appinfo/appinfo_62.vdf`), not a launch option of the user.
- The game writes `Changed Fullscreen mode to 2` (`GraphicsSettingsState.DisplayModeChanged`) three times a run: once after its settings load, twice when the level loads.
- `ForegroundLockTimeout` is 200000 ms: after 200 s without input, as while watching a video, Windows lets any process take the foreground.
- BepInEx opens a console window of the game's process, with a title, before Unity's window exists.

### Run A: today's launch under a passive observer (00:29:12 to 00:29:52)

The observer (`SetWinEventHook` on `EVENT_SYSTEM_FOREGROUND`, a poll of the foreground window and of the game's windows every 50 ms, Unity's `Player.log` read as it is written) changes nothing. `game.py run tests/e2e/e5a-scale-alone.cmd` passed. The user was in Orca and had typed 40 s before.

- 00:29:16.124: Steam's "Lancement…" window (`steamwebhelper.exe`) takes the foreground.
- 00:29:17.964: BepInEx's console takes it, then Steam's window again 1 ms later.
- 00:29:18.333: Orca again, by `game.py`'s first `give_focus`. `game_window()` returns the first visible titled window of the process: at that moment the console, so `send_to_back` sent the console behind, not the game.
- 00:29:19.247: a foreground event for Unity's window, shown maximized (rectangle -13,-13 to 3853,2077). The poll never saw it as the foreground window, nor above Orca: Windows denied it this time.
- No foreground event at the three `Changed Fullscreen mode to 2` lines (00:29:28.2, 00:29:39.3 twice).
- Total: 5 foreground changes, 3 of them to windows of Steam or of the game; 4 windows of the game's process on the user's desktop.

Why the game came back to the front in the runs of 00:00 to 00:04 is not reproduced: the user was then idle on a video, likely past the foreground lock's 200 s, and was active in run A. It was not pursued: the approach removes the game's windows from the user's desktop, whatever calls it makes.

### Run B: the game on a desktop of its own (00:30:48 to 00:31:25)

A scratch script: `CreateDesktopW("oth-mods-r16")`, `CreateProcessW` of `over the hill.exe -msTessOnce 1` with `lpDesktop` and `SteamAppId`/`SteamGameId`, the E.5a command file with two captures added, `quit`.

- The observer: zero foreground change, zero window of the game on the user's desktop, over the whole run.
- The process did not go back through Steam; the Steam API chose the user's profile (the save folder of their Steam account).
- 14 replies, none failed: the clicks to the lobby, `key F` (`control: /Keyboard/f`), `StateMerchantMenu` with `garage: true`, 119.9 fps, screen 3840x2019. The scale line `Stats scale built from 21/21 car(s) in 790 ms` is in the log.
- The garage capture shows the game, 3840x2019. The main menu capture is black: taken at the frame the menu state begins, likely during its fade; not verified.
- No `Screenmanager` value changed in the registry, and the `Settings` files are the same.

Each point left open here is settled in "Verified in the game" below, except what the user saw.

## Done (2026-12-20)

- `b0c1c6b` reverts `c77e68e`, the focus handed back through `AttachThreadInput`.
- `tools/game_desktop.py`: the Win32 calls. `start` creates the desktop `oth-mods-game` and starts an executable on it with variables added to its environment; the object it returns keeps the desktop's handle, because a new process joins its desktop by name at its first window call and Windows destroys a desktop with neither a handle nor a thread. `windows_of` lists the top level windows of an image's processes on the caller's desktop.
- `tools/game.py`: `launch` refuses to start without Steam running, starts `over the hill.exe -msTessOnce 1` on the desktop with `SteamAppId` and `SteamGameId`, and waits for OTH.CoDriver's `state` reply. It fails as soon as the process ends, and stops a game Steam started again in its place. `run` says, before it stops the game, whether the game has a window on the user's desktop. `game_window` and `send_to_back` are gone, and with them every focus call.
- `tools/codriver.py`: `run` takes `alive`, a callable that says whether the game's process still runs; the wait ends as soon as it does not. Without it a launch whose process died waited its 180 s.
- `tools/desktop_observer.py`: runs a command, prints every foreground change with its process meanwhile, counts the game's windows on the user's desktop, and exits 1 when the command passed but a window of the game or of Steam took the foreground or the game had a window there.
- ADR-015 amends ADR-013; `CLAUDE.md` has the new commands and the tools' roles.
- No unit test: the repository has no Python test level, and the change is operating system calls. The end-to-end runs below cover it.

## Verified in the game (2026-12-20, 00:40 to 00:42, without the user)

- Run C, `uv run tools/desktop_observer.py uv run tools/game.py run tests/e2e/e5a-scale-alone.cmd` (00:40:19 to 00:40:53): passed. Ready after 5 s, 12 replies, none failed, `game: no window of the game on the user's desktop`, the scale line `Stats scale built from 21/21 car(s) in 823 ms` in the log. The observer: 2 foreground changes, both the user's own (they went from Orca to Chrome during the run), 0 to a window of the game or of Steam, 0 window of the game: clean.
- Run D, `launch`, `codriver.py` and `stop` as three calls under the observer (00:41:15 to 00:41:41): each exited 0, so the game outlives the tool that created its desktop. 0 foreground change, 0 window of the game. The main menu capture taken 3 s after `StateMainMenu` shows the menu (3840x2019, mean brightness 190, 151, 148): run B's black capture was the fade.
- Around run D: the `Settings` files are the same, and no `Screenmanager` value of `HKCU\Software\Funselektor\over the hill` changed (only Unity's four session counters did).
- The failure branch, on a fake game folder whose `over the hill.exe` exits at once: `codriver: the game's process ended, 0 of 1 replies`, then `game: the process ended by itself, exit code 1`, exit code 2, within 3 s.
- `windows_of` sees windows where there are some: 95 of `explorer.exe` on the user's desktop, 0 of the game. Run A's observer, the same calls, had seen 4 windows of the game with the old launch.

## Not verified

- The observer's "NOT CLEAN" exit with the repository's version: it needs a window of the game or of Steam in front of the user. Run A's scratch version, the same hook and the same count, recorded 3 such foreground changes and 4 windows.
- `launch` when Steam is not running, a game Steam starts again in place of ours, a game that never answers and an interrupted `launch`: none happened, and causing the first two would put a window on the user's desktop.
- Run F was ready after 15 s where runs C and D took 5 s: not explained, the run passed.
- A first try of run D started WSL's `bash` instead of Git's (the observer starts its command without a shell): a "Remote Desktop" window of WSL took the foreground for a moment. The observer printed it; the run was started again with Git's `bash.exe`.

## Review (2026-12-20)

An agent without the session's context read the staged diff and the engineering rules. Every finding is fixed in the same commit:

- A game Steam starts again was looked for at once, before Steam had the time to start it, and would have stayed on the user's desktop: `launch` now waits up to 15 s for it and kills it.
- A `launch` that left early (no inbox yet at a first install, Ctrl+C, an error while waiting) closed the desktop's only handle and could leave a game nobody sees: `launch` now refuses to start without `BepInEx/plugins/OTH.CoDriver.dll`, creates the inbox itself, and kills the game when it is interrupted.
- A game that never answered was left running by `launch` alone, invisible since this change: it is killed, and the message says so.
- The observer: a window title outside the console's code page lost its line when the output was piped (`backslashreplace` now); the process number to image cache lived for the whole run although Windows reuses those numbers (it now lives one call); the events of the command's last moments were not read (one more look after it ends); a command that cannot start gives a message instead of a traceback.
- Smaller: `alive` asks `WaitForSingleObject` instead of comparing an exit code to 259; `EnumWindows` failing raises instead of counting no window; the exit code prints in hexadecimal; the handles are named as handles; `codriver.py`'s exit code 2 covers the ended process.
- Left as it is: the observer stamps a foreground change when it reads it, up to 50 ms after it happened.

After the fixes (00:46 to 00:48): the check, 7 steps. Run F, the E.5a run under the observer (00:47:24 to 00:48:07): passed, 0 foreground change, 0 window of the game, clean. The fake game folder: without the test mod, `game: no test mod at ...`, exit 2, nothing started; with a game that exits at once, `codriver: the game's process ended, 0 of 1 replies`, `game: the process ended by itself, exit code 0x1`, exit 2 after the 15 s wait for a restart by Steam. The observer on a command that does not exist: `observer: cannot start ...`, exit 1.

## The user's word (2026-12-20)

- Run G, asked by the user with their video in full screen as in the runs that had bothered them (00:50:29 to 00:51:03, started 20 s after their message): passed, ready after 6 s, 12 replies, the scale line in the log; the observer: 0 foreground change, 0 window of the game, clean.
- The user: they saw nothing, during run G and the runs before it, and validate R-16.
- Not replayed: a run after more than 200 s without any input from the user, the state in which Windows lets any process take the foreground. The game has no window on the user's desktop in that state either; offered to the user, who validated without it.

## Session close (2026-12-20)

- Commits on `feat/r7-othcarstats`: `b0c1c6b` (the revert of `c77e68e`), `de49627` (the launch on a desktop of its own, the observer, ADR-015), `9002ee2` (the user's word). On `main`: `d424484` and `0adb571`, R-16's line in the roadmap, `[~]` until R-7's PR ticks it.
- The two last commits of the branch were rewritten once before their first push, to take the number of the user's Steam account out of this journal: the repository becomes public.
- Verified: the check, 7 steps; runs C, D, F and G in the game, each clean under the observer; the user saw nothing.
- Not verified: the points listed above; the fixes that answered the review were not read again by a reviewer, E.11's review of the branch covers them.
- The `codriver-game-command-files` skill in the main checkout says the new launch (items 1, 4 and 11); it is not committed, with the other skill files the user has still to decide on.
- Next: R-7's E.6. Its runs in the game go through `uv run tools/game.py run <file>`, with no go word from the user.
