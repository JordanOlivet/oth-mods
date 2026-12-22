# R-6 E.7: the Keys view: a combination captured, a conflict named, a key cleared, a pad button captured, one mod's keys reset.
# Run it with `uv run tools/game.py run tests/e2e/r6-e7-keys.cmd`: game.py puts the settings back.
# It needs the game in French and the players' mods installed on 2026-12-22, their keys at their defaults: the view holds
# Better Shadows (1 key), Dynamic Weather (2), Fast Travel (1), OTH.GarageStatistics, OTH.ModSettings and Winters' menu.
# expect-log: Changed Better Shadows: BetterShadows/ToggleKey: Shift\+F2 -> F9
# expect-log: Changed Fast Travel: FastTravel/Key: X -> G
# expect-log: Changed OTH.GarageStatistics: Pad/PadTab: rightStickButton -> buttonNorth
wait until 120 topState StateMainMenu
wait seconds 2
pad device xbox
key F9
wait until 5 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
pad dpadUp
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Touches
pad buttonSouth
wait seconds 0.3
screenshot r6-e7-keys
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Value.text Maj+F2
# F9 is a key like another while one is waited for: it is taken, does not close the panel, and meets the panel's own.
key Enter
wait until 2 ui.OTH.ModSettings/Content/Settings/Row1/Value.text Appuie sur une touche
screenshot r6-e7-wait
key F9
wait until 2 ui.OTH.ModSettings/Content/Settings/Row1/Value.text F9  (!)
wait seconds 0.3
ui OTH.ModSettings/Content/Description
screenshot r6-e7-conflict
# Dynamic Weather's first key, cleared, then its two keys reset.
key DownArrow
wait seconds 0.2
key Enter
wait seconds 0.3
key Delete
wait until 2 ui.OTH.ModSettings/Content/Settings/Row3/Value.text Aucune
key DownArrow
wait seconds 0.2
key DownArrow
wait seconds 0.2
key Enter
wait seconds 0.3
screenshot r6-e7-reset
key Enter
wait until 2 ui.OTH.ModSettings/Content/Settings/Row3/Value.text Maj+F4
# Fast Travel's key takes no modifier. An arrow captured does not move the list, Escape keeps the old key.
key DownArrow
wait seconds 0.2
key Enter
wait seconds 0.3
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Settings/Row7/Value.text Bas  (!)
key Enter
wait seconds 0.3
key Escape
wait seconds 0.3
wait until 1 ui.OTH.ModSettings/Content/Settings/Row7/Value.text Bas  (!)
key Enter
wait seconds 0.3
key G
wait until 2 ui.OTH.ModSettings/Content/Settings/Row7/Value.text G
ui OTH.ModSettings/Content/Description
# OTH.GarageStatistics' first pad button, seven settings below.
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
screenshot r6-e7-pad
ui OTH.ModSettings/Content/Settings
key Enter
wait seconds 0.3
pad buttonNorth
wait seconds 0.3
ui OTH.ModSettings/Content/Settings
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
