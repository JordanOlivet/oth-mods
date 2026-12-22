# R-6 E.5: the panel of OTH.ModSettings over the main menu and over the game's settings menu, on the virtual pad and the keyboard.
# Run it with `uv run tools/game.py run tests/e2e/r6-e5-panel.cmd`. It changes no setting.
# Evidence: the replies, the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: OTH.ModSettings 0.1.0 loaded in game
# expect-log: Panel opened over StateMainMenu
# expect-log: Settings read: Better Shadows \d+, .*OTH.PebbleMultiplier 1
# expect-log: Mods button added to the settings menu after
# expect-log: Panel opened over StateSettingsMenu
# expect-log: Update cost with the panel open
wait until 120 topState StateMainMenu
wait seconds 2
pad device xbox
key F9
wait until 5 ui.OTH.ModSettings/Content/Title.text Mods
wait until 5 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
screenshot r6-mods
pad dpadDown
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Dynamic Weather
# LB and RB do nothing in the mods list.
pad rightShoulder
wait seconds 0.3
wait until 1 ui.OTH.ModSettings/Content/Mod.Name.text Dynamic Weather
pad dpadRight
wait seconds 0.3
pad dpadDown 1.5
wait seconds 0.3
screenshot r6-settings
pad leftShoulder
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
pad dpadDown
wait seconds 0.3
screenshot r6-choice
# B goes back to the mods, then closes the panel alone.
pad buttonEast
wait seconds 0.3
wait until 1 ui.OTH.ModSettings.active true
pad buttonEast
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
click Button - Settings
wait until 10 topState StateSettingsMenu
wait until 9 ui.OTH.ModSettings.Button.active true
wait seconds 0.5
ui OTH.ModSettings.Button
screenshot r6-button
click OTH.ModSettings.Button
wait until 5 ui.OTH.ModSettings.active true
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
key Escape
wait until 3 ui.OTH.ModSettings.active false
wait seconds 1
wait until 1 topState StateSettingsMenu
# The button keeps its text when the menu comes back from one of its pages.
click HUDButton
wait until 5 topState StateHUDSettingsMenu
wait seconds 0.5
pad buttonEast
wait until 5 topState StateSettingsMenu
wait seconds 0.7
wait until 2 ui.OTH.ModSettings.Button/Content/Text.text Mods
pad buttonEast
wait until 5 topState StateMainMenu
state
