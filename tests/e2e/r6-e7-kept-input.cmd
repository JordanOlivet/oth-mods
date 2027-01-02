# R-6 E.7: a key pressed while the panel waits for one, or while a value is typed, does not reach the other mods.
# It needs OTH Mod Manager on, which the players turned off on 2027-01-02: rename OTH.Core.dll_disabled for the run.
# Run it with `uv run tools/game.py run tests/e2e/r6-e7-kept-input.cmd`: game.py puts the settings back.
# The witness is OTH Mod Manager, which opens its page on F7: the game's screen changes and the panel closes. F7 is pressed
# while the panel waits for a key, then while a number is typed: the panel stays. Pressed in the list, it is heard.
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
key UpArrow
wait seconds 0.2
key Enter
wait seconds 0.3
key Enter
wait seconds 0.3
key F7
wait until 2 ui.OTH.ModSettings/Content/Settings/Row1/Value.active true
wait seconds 1
ui OTH.ModSettings/Content/Settings/Row1/Value
screenshot r6-e7-kept-key
wait until 1 topState StateMainMenu
wait until 1 ui.OTH.ModSettings.active true
# The shadow distance, typed.
key PageDown
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
key DownArrow
wait seconds 0.2
key DownArrow
wait seconds 0.2
key DownArrow
wait seconds 0.2
key Enter
wait seconds 0.3
type 9
key F7
wait seconds 1
wait until 1 topState StateMainMenu
wait until 1 ui.OTH.ModSettings.active true
screenshot r6-e7-kept-typing
key Escape
wait seconds 0.5
wait until 1 ui.OTH.ModSettings.active true
# In the list nothing is kept: the mod hears F7.
key F7
wait until 3 ui.OTH.ModSettings.active false
state
