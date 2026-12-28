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
- The game's options already hold vegetation density and distance, volumetric light, ambient occlusion, shadows and soft shadows, the terrain's pixel error (`GraphicsSettingsState`). What each does against the mod's settings is not measured yet.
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

Not verified: driving, other areas, weathers and hours, the processor's power, the look of each setting, multiplayer.

Tests: `tools/bench.py` (its figures, its changes to the preferences, its order) and the `frames` command, unit level; each new test function was seen failing on a planted bug.
