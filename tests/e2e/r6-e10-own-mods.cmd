# R-6 E.10 and R-23: our own mods in the panel, by their tags: display names, French names, sections, bounds and choices.
# Run it with `uv run tools/game.py run tests/e2e/r6-e10-own-mods.cmd`: game.py puts the settings back.
# It needs the game in French, the multiplier at 2 and the units metric, their defaults.
# expect-log: Pebble Multiplier 0.2.0 loaded: pebble gains x2
# expect-log: Garage Statistics 0.2.0 loaded in game
# expect-log: Mod Settings 0.2.0 loaded in game
# expect-log: Multiplier changed: x2 -> x1
# expect-log: Changed Garage Statistics: Card/Units: Metric -> Imperial
# expect-log: Every setting the completing file names for a loaded mod exists
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod15
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Pebble Multiplier
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Multiplicateur
key Enter
wait seconds 0.3
# 1 is the lowest: a second step down leaves it there.
key LeftArrow
wait until 3 ui.OTH.ModSettings/Content/Settings/Row1/Value.text 1
key LeftArrow
wait seconds 0.3
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Value.text 1
screenshot r6-e10-pebble
key Escape
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod8
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Garage Statistics
screenshot r6-e10-garage
ui OTH.ModSettings/Content
# Under the switch and the first section's title: the card, then its units.
wait until 1 ui.OTH.ModSettings/Content/Settings/Row2/Label.text Fiche de performances
key Enter
wait seconds 0.2
key DownArrow
wait seconds 0.2
key RightArrow
wait until 3 ui.OTH.ModSettings/Content/Settings/Row3/Value.text Impériales
key UpArrow
wait seconds 0.2
key Escape
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod11
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Mod Settings
# The panel has no switch: its key is its first line.
wait until 1 ui.OTH.ModSettings/Content/Settings/Row0/Label.text Ouvrir le panneau
screenshot r6-e10-own
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
