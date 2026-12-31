# 2026-12-28 — R-8 Performance Fixes rework

Performance Fixes 0.3.1 (Hansenbansen, Nexus page 68) trades slight image changes for a lighter load on the graphics card. Neither player lacks frames: they use it so the game runs as well as it can, for less power at the same frame rate (the user's word, 2026-12-28).

## Plan, validated by the user on 2026-12-28

1. Measure the game as it is now: without the mod, with its "Image unchanged" profile, with its "Tuned" one (the players' settings). Read the card's power, the average rate and the 1 %, 0.1 % and 0.01 % lows: the stutters matter more to the user than the average.
2. Decide with the user. Under 10 W gained by "Tuned", the subject is dropped. From 10 W on, each setting is measured alone, against the game's own options too, and only those that save without a visible difference are kept.
3. A reading agent writes the spec of what is kept; the user reads it and its design is challenged (ADR-018).
4. The rework.

Left out from the start: the resolution that follows a target rate, and the experimental terrain, slower in most areas by the author's note. The other players' headlight shadows cannot be measured alone.

## Found

- The game has a benchmark, armed by its command line: `-benchmark -benchmarkIndex <1 or 2> -benchmarkTime 13:00 -benchmarkNoQuit`, also `-benchmarkArea`, `-benchmarkWeather`, `-benchmarkOut`, `-benchmarkFreezePose` (its text says the last one makes captures comparable pixel by pixel). It flies the camera over R1A1_Valley along a fixed path and logs that it writes no save.
- The game's options already hold vegetation density and distance, volumetric light, ambient occlusion, shadows and soft shadows, the terrain's pixel error (`GraphicsSettingsState`). They are measured against the mod's settings below.
- The cap of about 120 frames per second seen in R-5 fits vertical sync on a 120 Hz display, which is on in the player's settings.

## Measure of 2026-12-28, 20:44 to 21:06

`tools/bench.py`, 4 rounds, order turned each round, one start of the game per run. RTX 4070 Ti SUPER (285 W limit), 3840 x 2019, Ultra, DLSS, vertical sync at 120 Hz, clear weather, 13:00, game 26.12.22, the other installed mods on. No other session ran a game or a bench.

| Flyby | Variant | W (each run) | GPU load | Average | 1% low | 0.1% low |
|---|---|---|---|---|---|---|
| 1 | without the mod | 248.8 (247, 250, 249, 250) | 96 % | 106.0 | 59.5 | 56.6 |
| 1 | Image unchanged | 254.9 (253, 256, 255, 256) | 95 % | 109.4 | 59.3 | 54.3 |
| 1 | Tuned | 236.8 (237, 237, 236, 237) | 87 % | 119.9 | 111.4 | 71.8 |
| 2 | without the mod | 240.3 (240, 240, 240, 241) | 93 % | 114.6 | 59.9 | 59.8 |
| 2 | Image unchanged | 243.7 (244, 244, 243, 244) | 90 % | 117.1 | 59.9 | 59.7 |
| 2 | Tuned | 214.6 (216, 214, 214, 214) | 78 % | 120.0 | 115.6 | 91.6 |

- "Tuned" passes the 10 W threshold on both flybys (12 and 26 W less), and holds the 120 of the display where the game alone does not.
- A low near 60 is a frame that misses one refresh of the display: 16.7 ms in place of 8.3.
- "Image unchanged" gives 2 to 3 % more frames for 1 to 2 % more power, so under 1 % more frames per watt: too little to tell from this measure.
- The 0.01 % low is not given: 8 500 frames per row make it one frame.
- Two single runs with "Tuned" before the series (20:41 and 20:42) had slower frames, with a 1 % low of 20.6 on the second flyby by the game's own count. None of the 24 runs shows it again. The cause is not known.

## Each setting of "Tuned" (22:08 to 22:45)

"Tuned" with one setting turned off at a time, 3 rounds: at a steady 120 frames per second, the power that comes back is what the setting saves. Every average is between 119.6 and 120.0.

| Setting | Flyby 1 | Flyby 2 | Against the game alone, on captures |
|---|---|---|---|
| Fog grid 12 px | 13 W | 12 W | none told apart from two captures of the same thing |
| Ambient occlusion at half resolution | 8 W | 4 W | grass edges slightly jagged from the car, seen close |
| Upscaler input x 0.94 | 8 W | 6 W | none told apart |
| LOD bias 1.5 | 6 W | 6 W | visible: distant trees become flat shapes |
| Grass from 70 m | 6 W | 3 W | slight, from the air |
| Fog history swap and water pre-pass | 1 W | 0 W | not captured |

The captures: the first flyby's camera frozen 8 s in, and the parked car on the same map, clear weather, 13:00, one per setting and two of the game alone for the noise. A still image shows neither shimmer in motion nor dense fog. The 70 m of the grass are beyond what the car's view shows.

## The game's own options (22:59 to 23:14)

2 rounds. OTH.CoDriver applies an option for the run, without saving it (`graphics VolumetricLight 2`): the players have volumetric light at 3, ambient occlusion at 4, vegetation density at 4.

| Variant | W, flyby 1 | W, flyby 2 | Average | 1% low |
|---|---|---|---|---|
| Tuned | 238.7 | 216.1 | 120.0 / 120.0 | 119.8 / 119.8 |
| Tuned, the fog by the game's option at 2 | 239.4 | 216.5 | 119.9 / 119.9 | 112.8 / 114.5 |
| Tuned, the occlusion by the game's option at 3 | 238.1 | 215.8 | 120.0 / 120.0 | 117.4 / 117.1 |
| No mod, the three options one level lower | 244.3 | 228.9 | 115.6 / 118.9 | 58.1 / 62.9 |

- The game's options for the fog and the occlusion, one level lower, save the same power as the mod's settings, within 1 W: those two need no mod.
- The three options alone do not replace "Tuned": 6 and 13 W more, and the 120 not held. What the game's options tried here do not give is the finer upscaler input, the LOD bias and the grass distance.
- The options were applied just before the recording, so a hitch they cause counts in the lows of their three rows: compare their power, not their lows.
- "Tuned" had a 1 % low of 111, 110 and 120 on the first flyby in the three series: the lows compare within a series, not between them.

**Decision of the user (2026-12-28): a reduced rework, with three settings: the upscaler's input, the LOD bias, the grass distance.** The fog and the occlusion are left to the game's own options, one level lower. Dropped: the fog history swap, which changes the game's code in memory, and the water pre-pass, for 1 W at most; the terrain renderer; the resolution that follows a target rate; the other players' headlight shadows. The rework is worth its simplicity and its strength against updates, not more power saved than "Tuned". Keeping the original as it is was offered too.

Not measured: the upscaling mode one step lower, the vegetation density alone.

Not verified: driving, other areas, weathers and hours, the processor's power, the look of each setting, multiplayer.

Tests: `tools/bench.py` (its figures, its changes to the preferences, its order) and the `frames` command, unit level; each new test function was seen failing on a planted bug.

## Spec

`docs/specs/PerformanceFixes.md`, written by a reading agent on 2026-12-28 for the three settings only, against ADR-010's whole mod: the measures ruled the rest out first. The orchestrating session read the spec and the agent's report only, scanned the spec for code-like text and private details (none), and checked that the decompiled folder is gone. Nothing in it was observed in the game.

## Design settled with the user (2026-12-28, ADR-018)

It wins over the spec. The user was given the spec's sections 1, 2 and 10 to read, and accepted:

- One number per setting and no switch: the game's own value turns the setting off.
- Defaults: internal resolution 0.94, grass distance 70 m, LOD bias left at the game's value, since its effect shows. It can still be lowered.
- Names that say what the setting does, not DLSS.
- The player is told when a setting has no effect.
- The log gives the game's value and ours at each application and each restoration.
- The mod stands aside, and says so, while the original is loaded: the resolution would be reduced twice.
- Name: OTH.PerformanceTuning, shown as "Performance Tuning".

## Plan of the implementation (accepted by the user, 2026-12-28)

1. E.1, the facts the spec only deduces. OTH.CoDriver's `state` gives the LOD bias, the quality level, the pipeline's `renderScale`, the upscaler's input size and the plants' distances. One run without the original and one with it answer the open questions of the spec's section 12 that the design rests on, first of them: does the upscaling framework write its ratio at every frame. If it does not, the approach for the resolution is changed before any code of the mod.
2. E.2, the core: bounds, what to write and what to put back, why a setting has no effect. Unit tests.
3. E.3, the game layer and the entries with their `ModSettingTag`. Command files for each line of the spec's section 11 that needs no eye.
4. E.4, the measures: `tools/bench.py`, the game with the two options one level lower and the new mod, against "Tuned" and against the game alone; the per-frame cost of the mod.
5. E.5, the user's play test while driving, the review of the diff, the PR.

How the player is told that a setting has no effect: the setting's description gives the conditions, and the log gives the live reason. The user's choice (2026-12-28), over a live status in `ModSettingTag`, which would have changed OTH.ModSettings.

## E.1, the facts (2026-12-28)

Read with OTH.CoDriver's `graphics` (`tests/e2e/r8-e1-facts.cmd`), once without the original and once with it, on its "Tuned" preset, at 3840x2019 in Balanced:

- The upscaling framework writes its ratio and its size at every frame: with the original on, the input stays at 2123x1116 and does not shrink from frame to frame. The spec's approach, following `BeginCameraRendering`, holds.
- After the game's preset went from Ultra to High with the original on, one reading gave 1995x1049, the setting applied twice. The cause is not known. The rework takes its share from the mode's own factor, not from the value in place, so a second call gives the same result; the same change read 2123x1116 with it.
- LOD bias: 2 at Ultra, 1 at High, 0.7 below; the engine keeps one per quality level, so a value written at Ultra is found again there.
- Grass: six kinds of plants, thinning from 200 m, drawn up to 210 m, or 120 m with the vegetation distance at 2. No graphics option and no preset writes the 200 m again; loading a map does.

## E.2 and E.3, the mod (2026-12-28 and 2026-12-29)

`LoweredValue` holds a value of the game under a limit: never raised, given back when the limit goes, and any value it did not write is a new one of the game. `InternalResolution` gives the share. The game layer checks the LOD bias and the grass once a second rather than following the game's preset method, so a new map, a preset and a setting moved in the panel take the same path. The resolution has nothing to give back: the framework writes its own at the next frame.

Seen in the game, on the desktop of its own:

| Check | Evidence |
|---|---|
| The upscaler's modes, the vegetation and lighting options and the presets | `r8-e1-facts.cmd` with `LodBias = 1.5`: 2123x1116 in Balanced, 2406x1265 in Quality, the game's own in Performance and Ultra Performance; LOD bias 1.5 at Ultra, 1 and 0.7 kept below; grass at 70 m throughout |
| The three settings moved in the panel during play, then given back | `r8-e3-live.cmd` passed: 2258x1187, 200 m and 2 read back at the end |
| A map left and loaded again | `r8-e3-reload.cmd` passed: `200 -> 70 m` logged once per loading |
| The original loaded too | the warning, and no other line of the mod |
| The cost per frame | `Update` mean 0.003 ms, worst 2.5 ms (a grass application); the upscaler hook mean 0.002 ms per call, worst 4.2 ms, over a run of 5127 frames |

Unit tests: 13, each test function seen failing on a planted bug.

## Review of the diff (2026-12-29)

By an agent without the author's context: nine findings, all taken.

- `tools/bench.py` kept the preferences and the DLLs' names of before a run in memory only, so a bench killed in the middle lost them: they are on the disk until they are put back, a cut bench refuses the next one, `--restore` puts them back. Every change is checked before the first run, two variants of one name are refused, and a series with no measured run prints no report. Its docstring says that it sets the MelonLoader mods' preferences only.
- One exception stopped the LOD bias or grass check for the session, with the values left lowered: five in a row are needed, and the warning says that what was lowered stays so.
- The log now says when a setting has no effect: the LOD bias under the limit already, the upscaler turned off.
- The command files assert the values read back (`wait until graphics.<field>`) instead of printing them.
- OTH.CoDriver: an error the game throws in `graphics` is given as it is, and `state` no longer searches the scene for the benchmark at each read.
- README and STATUS had nothing on the mod.

The fixes were seen in the game: `r8-e3-live.cmd` and `r8-e3-reload.cmd` passed with their new assertions, `r8-e1-facts.cmd` logged `LOD bias: 1.5 has no effect at quality level 3, the game's is 1 already`. Not seen: a check that fails and is tried again, the upscaler turned off.

## E.4, the measures (2026-12-29, 00:17 to 00:41)

Same machine and flybys as series 1 to 3, nothing else loading the card. "Rework" is OTH.PerformanceTuning at its defaults of then, a LOD bias of 2, with the game's volumetric fog option at 2 and ambient occlusion at 3; the game alone, the original on "Tuned" and the rework took turns, three runs each. The two rows with a lower LOD bias are a series of two runs each, just after. "Late" counts the frames over 12.5 ms in a run, a refresh missed at 120 Hz. It and the lows leave out the first 60 frames, where the game's options applied just before the recording hitch.

| Variant | W, flyby 1 / 2 | Average | 1% low | 0.1% low | Late frames per run |
|---|---|---|---|---|---|
| Game alone | 250.3 / 240.6 | 105.1 / 114.4 | 60 / 60 | 60 / 60 | 293 / 100 |
| Original, Tuned (LOD bias 1.5) | 239.1 / 215.4 | 120.0 / 120.0 | 120 / 116 | 120 / 90 | 0 / 1 |
| Rework, LOD bias 2 (the game's) | 241.6 / 221.7 | 119.0 / 119.9 | 69 / 118 | 60 / 103 | 17 / 0 |
| Rework, LOD bias 1.75 | 240.4 / 219.6 | 119.7 / 119.7 | 104 / 107 | 60 / 60 | 4 / 3 |
| Rework, LOD bias 1.5 | 238.1 / 217.0 | 119.8 / 119.9 | 117 / 117 | 100 / 96 | 1 / 1 |

- The rework with a LOD bias of 2 saves 9 and 19 W on the game alone. It takes 3 and 6 W more than "Tuned", and misses about 17 refreshes in the 20 s of the heavier flyby.
- The LOD bias explains the gap: at 1.5 it saves 12 and 24 W on the game alone, the rework is within 2 W of "Tuned", one way and the other, and misses about one refresh per run.

**Decision of the user (2026-12-29): the LOD bias defaults to 1.5**, over the game's own value settled before the measures. It is the value of the original's "Tuned" preset, so the look they already play with.

## Second review and last runs (2026-12-29)

A second agent reviewed the commits made since the first review: six findings, five fixed.

- A LOD bias written but not sent to GPU Instancer was not sent again at the next check. The retry is now in the core (`RetriedCheck`, three tests, each seen failing on a planted bug), and tells the check that the one before it failed.
- `tools/bench.py` could leave `nvidia-smi` running when the copy of the mods failed.
- Wrong or stale sentences in the README and in E.4, and a log line without its figures after a retry.
- Left as it is: the "no effect" log of the LOD bias has no unit test. It is one comparison in the game layer, seen in the game.

On the final code, with the original turned off and the defaults of 0.94, 70 m and 1.5: the lines of `r8-e1-facts.cmd`, `r8-e3-live.cmd` and `r8-e3-reload.cmd` all passed.

Not verified: the user's drive, multiplayer, other maps, weathers and hours, the upscaler turned off, a check that fails in the game.

**The user accepted the mod for the merge without a play test (2026-12-31).** The look and the smoothness while driving stay unseen by them.
