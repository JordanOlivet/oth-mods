# R-31: the "Mods" buttons of the game's settings menu and of its pause menu, reached with the virtual pad alone.
# Run it with `uv run tools/game.py run tests/e2e/r31-menu-buttons.cmd`. It needs OTH Mod Manager off, whose own button stands
# in the pause menu. It changes no setting, but it reaches play: game.py puts the save back. In each menu the pad goes to
# "Mods", A opens the panel, B closes it, and the pad goes up past the line above "Mods": what A does there says that this
# line did not hold the selection.
# expect-log: Mods button added to the settings menu after
# expect-log: Mods button added to the pause menu after
# expect-log: Panel opened over StateSettingsMenu
# expect-log: Panel opened over StatePauseMenu
wait until 120 topState StateMainMenu
wait seconds 2
pad device xbox
click Button - Settings
wait until 10 topState StateSettingsMenu
wait until 9 ui.OTH.ModSettings.Button.active true
wait seconds 1
# Up from the first line goes to the last one.
pad dpadUp
wait seconds 0.4
pad buttonSouth
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.5
pad buttonEast
wait until 3 ui.OTH.ModSettings.active false
wait seconds 1
pad dpadUp
wait seconds 0.4
pad dpadUp
wait seconds 0.4
screenshot r31-settings-up
pad buttonSouth
wait until 5 topState StateProfileSettingsMenu
wait seconds 1
pad buttonEast
wait until 5 topState StateSettingsMenu
wait seconds 1
pad buttonEast
wait until 5 topState StateMainMenu
wait seconds 1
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
pad startButton
wait until 5 topState StatePauseMenu
wait until 8 ui.OTH.ModSettings.PauseButton.active true
wait seconds 1
# Resume, photo mode, settings, mods.
pad dpadDown
wait seconds 0.4
pad dpadDown
wait seconds 0.4
pad dpadDown
wait seconds 0.4
screenshot r31-pause-mods
pad buttonSouth
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.5
pad buttonEast
wait until 3 ui.OTH.ModSettings.active false
wait seconds 1
wait until 1 topState StatePauseMenu
# Up to the first line, Resume.
pad dpadUp
wait seconds 0.4
pad dpadUp
wait seconds 0.4
pad dpadUp
wait seconds 0.4
pad buttonSouth
wait until 5 topState StateGame
wait seconds 1
# The menu opened again: one button still, or the line under it would open the panel in place of the game's feedback page.
pad startButton
wait until 5 topState StatePauseMenu
wait until 8 ui.OTH.ModSettings.PauseButton.active true
wait seconds 1
screenshot r31-pause-again
pad dpadDown
wait seconds 0.4
pad dpadDown
wait seconds 0.4
pad dpadDown
wait seconds 0.4
pad dpadDown
wait seconds 0.4
pad dpadUp
wait seconds 0.4
pad buttonSouth
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.5
pad buttonEast
wait until 3 ui.OTH.ModSettings.active false
wait seconds 1
pad dpadDown
wait seconds 0.4
pad buttonSouth
wait until 5 topState StateFeedbackMenu
