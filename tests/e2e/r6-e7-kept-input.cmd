# R-6 E.7: a key pressed while the panel waits for one, or while a value is typed, does not reach the other mods.
# Run it with `uv run tools/game.py run tests/e2e/r6-e7-kept-input.cmd`: game.py puts the settings back.
# The witness is OTH.CoDriver: `codriver.keyHeard` says whether the game's keyboard read the last key as down, which is what a
# mod that reads the keyboard sees. F7 is pressed while the panel waits for a key, then while a number is typed: the panel takes
# it and the keyboard never shows it. Pressed in the list, it is heard, or the two checks before would prove nothing.
# It needs the game in French and Better Shadows first in the list.
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
key UpArrow
wait seconds 0.2
key Enter
wait seconds 0.3
key Enter
wait until 2 ui.OTH.ModSettings/Content/Settings/Row1/Value.text Appuie sur une touche
key F7
wait until 1 codriver.keyHeard false
wait until 2 ui.OTH.ModSettings/Content/Settings/Row1/Value.text F7
screenshot r6-e7-kept-key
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
wait until 2 ui.OTH.ModSettings/Content/Settings/Row4/Value.text 9|
key F7
wait until 1 codriver.keyHeard false
wait until 1 ui.OTH.ModSettings/Content/Settings/Row4/Value.text 9|
screenshot r6-e7-kept-typing
key Escape
wait seconds 0.5
wait until 1 ui.OTH.ModSettings.active true
# In the list nothing is kept: the other mods hear F7.
key F7
wait until 1 codriver.keyHeard true
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
