# R-8, E.1: what the game does to the upscaler's input, the LOD bias and the grass distance when its options change.
# Run it in the game's benchmark, which writes no save, with the mods to compare on or off:
# uv run tools/game.py run tests/e2e/r8-e1-facts.cmd --game-arguments="-benchmark -benchmarkIndex 1 -benchmarkTime 13:00 -benchmarkNoQuit"
# Read the `graphics` replies one after the other: a value that comes back to the game's own after an option is one to watch.
wait until 120 benchmarkRunning true
wait seconds 3
graphics
wait seconds 5
graphics
graphics UpscalingQuality 0
wait seconds 1
graphics
graphics UpscalingQuality 1
wait seconds 1
graphics
graphics UpscalingQuality 3
wait seconds 1
graphics
graphics UpscalingQuality 2
graphics VegetationDistance 2
wait seconds 3
graphics
graphics VegetationDistance 4
graphics VegetationDensity 2
wait seconds 3
graphics
graphics VegetationDensity 4
graphics LightingQuality 2
wait seconds 2
graphics
graphics LightingQuality 4
graphics QualityPreset 3
wait seconds 3
graphics
graphics QualityPreset 2
wait seconds 2
graphics
graphics QualityPreset 4
wait seconds 3
graphics
