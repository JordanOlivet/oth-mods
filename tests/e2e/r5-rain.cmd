# R-5: what rain does to the ground, read before any rework: dry, 30 s and 110 s of rain, then 10 s and 40 s after it.
# Run it with `uv run tools/game.py run --timeout 600 tests/e2e/r5-rain.cmd` (about 3 min 30). It reaches play, so the game
# saves the profile: game.py puts the save back once the game closed (ADR-023). Read `environment` in the state replies.
# The weather may move on by itself during the 110 s: compare two runs on their dry captures and the ones after the rain.
wait until 120 topState StateMainMenu
wait seconds 2
pad device xbox
click Button - Singleplayer
wait until 30 topState StateRegionSelectionMenu
click RegionSelectionMenu(Clone)/Viewport/#0
wait until 30 topState StateAreaSelectionMenu
click AreaSelectionMenu(Clone)/Viewport/#0
wait until 180 topState StateLobbyMenu
wait seconds 3
pad buttonSouth
wait until 10 topState StateMapScreen
wait seconds 1
pad buttonSouth
wait until 40 topState StateGame
wait seconds 6
weather Clear_Canada
wait until 5 environment.weather Clear_Canada
time 13
wait until 5 environment.hours 13
wait seconds 10
state
screenshot r5-1-dry
weather Heavy_Precipitation_Canada
wait until 5 environment.weather Heavy_Precipitation_Canada
wait seconds 30
state
screenshot r5-2-rain30
wait seconds 80
state
screenshot r5-3-rain110
weather Clear_Canada
wait until 5 environment.weather Clear_Canada
time 13
wait until 5 environment.hours 13
wait seconds 10
state
screenshot r5-4-after10
wait seconds 30
state
