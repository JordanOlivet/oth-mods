# R-6 E.6: values typed, slid with the mouse, reset and put back, on Dynamic Weather's "Odds clear" (row 4, from 0 to 5).
# Run it with `uv run tools/game.py run tests/e2e/r6-e6-editing.cmd`: game.py puts the settings back.
# It needs the game in French, and Dynamic Weather third in the list, under the keys, with its odds at their default, 1.
# expect-log: Changed Dynamic Weather: DynamicWeather/OddsClouds: 1 -> 3
# expect-log: Panel closed, cursor visible True
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
# The mouse: a mod, then the middle of a setting's bar, then its right arrow.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod2
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Dynamic Weather
# Another mod is only lit under the mouse.
mouse over OTH.ModSettings/Content/Mods/Mod5
wait seconds 0.2
screenshot r6-e7-hover
wait until 1 ui.OTH.ModSettings/Content/Mod.Name.text Dynamic Weather
mouse 0.5 OTH.ModSettings/Content/Settings/Row4/Bar
wait until 3 ui.OTH.ModSettings/Content/Settings/Row4/Value.text 2,5
mouse 0.5 OTH.ModSettings/Content/Settings/Row4/Right
wait until 3 ui.OTH.ModSettings/Content/Settings/Row4/Value.text 2,6
screenshot r6-e6-mouse
# Backspace puts back the value from before.
key Backspace
wait until 3 ui.OTH.ModSettings/Content/Settings/Row4/Value.text 1
# Typing: the first character replaces the number, F9 does not close, a value that is no number stays to be corrected.
key Enter
wait seconds 0.3
type -,-
wait until 3 ui.OTH.ModSettings/Content/Settings/Row4/Value.text -,-|
key F9
key Enter
wait until 3 ui.OTH.ModSettings/Content/Description/Note.text Ce n'est pas un nombre
screenshot r6-e6-typing
key Backspace
key Backspace
key Backspace
type 9
key Enter
# Above the bound of 5, the value stops there.
wait until 3 ui.OTH.ModSettings/Content/Settings/Row4/Value.text 5
key Delete
wait until 3 ui.OTH.ModSettings/Content/Settings/Row4/Value.text 1
key Enter
wait seconds 0.2
type 4
key Escape
wait until 3 ui.OTH.ModSettings/Content/Settings/Row4/Value.text 1
# The next setting is raised, then the whole mod reset from the mods list, on the pad.
pad dpadDown
wait seconds 0.2
mouse 0.8 OTH.ModSettings/Content/Settings/Row5/Bar
wait until 3 ui.OTH.ModSettings/Content/Settings/Row5/Value.text 4
pad buttonEast
wait seconds 0.3
pad buttonWest
wait seconds 0.3
screenshot r6-e6-reset
pad buttonEast
wait seconds 0.3
wait until 2 ui.OTH.ModSettings/Content/Settings/Row5/Value.text 4
pad buttonWest
wait seconds 0.3
pad buttonSouth
wait until 3 ui.OTH.ModSettings/Content/Settings/Row5/Value.text 1
# The footer's hints take a click: into the settings, then typing.
pad buttonSouth
wait seconds 0.3
key Enter
wait seconds 0.2
type 3
wait seconds 0.2
mouse 0.5 OTH.ModSettings/Content/Hints/Hint0
wait until 3 ui.OTH.ModSettings/Content/Settings/Row5/Value.text 3
screenshot r6-e6-changed
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
