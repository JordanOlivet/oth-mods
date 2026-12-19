# ADR-015 — The game the tool launches runs on a Win32 desktop of its own, invisible to the user

**Date**: 2026-12-20 · **Status**: accepted · **Amends**: ADR-013 (its launch through Steam)

ADR-013's `tools/game.py` launched the game through Steam, then sent its window behind the others and gave the focus back. Each run still took the user's screen while they watched a video. A passive observer of the foreground window showed why (journal 2026-12-20-r16-invisible-game): a launch puts three windows in front of the user within three seconds (Steam's "Launching…" window, BepInEx's console, Unity's maximized window), the tool sent the console behind instead of the game, and after 200 s without input Windows lets any process take the foreground. The user asked on 2026-12-20 that a run be invisible to them, and refused a fix that takes the focus back after the game took it.

## Decision

- `tools/game.py launch` creates a Win32 desktop (`CreateDesktopW`, named `oth-mods-game`) and starts the game's executable itself on it (`CreateProcessW`, `STARTUPINFO.lpDesktop`). Windows shows one desktop at a time, the one that receives the user's input, and window messages do not cross from one desktop to another: the game has no window, no taskbar button and no foreground change on the user's desktop, whatever it does with its windows. The game renders there as usual: captures, `ui`, `click` and `key` work.
- The tool passes the arguments of the game's launch configuration in Steam (`-msTessOnce 1`) and sets `SteamAppId` and `SteamGameId` in the game's environment, as Steam does, so the Steam API does not ask Steam to start the game again. Steam must be running; `launch` fails when it is not.
- The tool no longer looks for the game's window, moves it or changes the focus.
- `launch` fails as soon as the process it started ends, and kills a game Steam starts again in its place within 15 s: that one would be on the user's desktop. It also kills a game that does not answer, or that it was interrupted while waiting for: nobody would see it run.
- `tools/desktop_observer.py` runs a command and records every foreground change and the game's windows on the user's desktop meanwhile. A run is invisible when it reports none of the game's or Steam's: that is the measure, not a look at the screen.

## Consequences

- A dialog the game opens (a crash handler, a BepInEx error box) is as invisible as the rest: the tool's deadlines and `stop`'s kill end such a game, and its log says why.
- Launched outside Steam, the game has no Steam overlay, and Steam does not sync its cloud saves around the run.
- The game's sound still plays: a desktop does not isolate audio.
- When the publisher changes the launch arguments in Steam, the constant in `tools/game.py` follows by hand.

## Rejected alternatives

- Taking the focus back after the game took it (`SetForegroundWindow` through `AttachThreadInput`, or a loop): it fights the symptom, the user sees the game in between, and Windows refuses it at times.
- A no-activate show state at the start (`STARTUPINFO.wShowWindow`) and the window at the bottom: it covers the first `ShowWindow` call of one window, and the game applies its display mode again three times a run.
- Unity's `-batchmode`: the player then "doesn't display anything or accept user input" (Unity's manual), so captures and the path a player takes are at risk. Not tried.
- Unity's `-parentHWND`, the game embedded in a window of the tool: that window is still on the user's desktop. Not tried.
- Intercepting the game's window calls from the test mod: it patches the game under test.
