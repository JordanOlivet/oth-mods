# R-8, E.3: a map left and loaded again: the grass comes back with the game's distance, and is lowered again.
# Run it with `uv run tools/game.py run tests/e2e/r8-e3-reload.cmd`, Performance Fixes off and the mod at its defaults.
# Not in the same call as r8-e3-live.cmd, which leaves the settings at the game's own values. It reaches play: game.py puts the save back. The log shows `Full grass distance: 200 -> 70 m` once per loading.
# expect-log: Full grass distance: 200 -> 70 m, the game's is 200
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
wait until 5 graphics.grass.thinningFrom 70
key Escape
wait until 5 topState StatePauseMenu
wait seconds 1
click PauseMenu(Clone)/ButtonList/MainMenuButton
wait until 5 topState StateExitToMainMenuModal
wait seconds 1
# The Escape above made the keyboard the current device: a pad press would only make the pad current again.
key Enter
wait until 40 topState StateMainMenu
wait seconds 2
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
wait until 5 graphics.grass.thinningFrom 70
