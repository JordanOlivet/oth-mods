# R-6 E.5: the panel while driving and over the pause menu, on the virtual pad.
# Run it with `uv run tools/game.py run tests/e2e/r6-e5-play.cmd`. It changes no setting, but it reaches play, so the game
# saves the profile: game.py puts the save back once the game closed (ADR-023).
# expect-log: Panel opened over StateGame
# expect-log: Panel opened over StatePauseMenu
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
wait seconds 4
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
pad buttonSouth
wait seconds 0.3
pad dpadDown
wait seconds 0.3
screenshot r6-play
# The game under the panel hears none of it.
wait until 1 topState StateGame
pad buttonEast
wait seconds 0.3
pad buttonEast
wait until 3 ui.OTH.ModSettings.active false
wait seconds 1
wait until 1 topState StateGame
pad startButton
wait until 5 topState StatePauseMenu
wait seconds 1
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
screenshot r6-pause
pad buttonEast
wait until 3 ui.OTH.ModSettings.active false
wait seconds 1
# B closed the panel alone, and the pause menu hears the pad again.
wait until 1 topState StatePauseMenu
pad buttonEast
wait until 5 topState StateGame
