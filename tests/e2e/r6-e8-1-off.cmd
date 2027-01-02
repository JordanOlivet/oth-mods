# R-6 E.8, first start: mods turned off and on from the panel, the warning, the mods without a switch.
# Run the three files together: `uv run tools/game.py run tests/e2e/r6-e8-1-off.cmd tests/e2e/r6-e8-2-on.cmd tests/e2e/r6-e8-3-back.cmd`:
# each has its own start of the game, on the DLLs the one before renamed, and game.py gives every DLL its name back at the end.
# They need the game in French and the players' mods of 2027-01-02: Elevation, OTH.PebbleMultiplier and OTH.PerformanceTuning on; OTH Mod Manager, 4Runner, Accessory Editor, Baja Bug, Gunther's Performance Plus, OTHCarStats, Over the Hill Unlimited, Performance Fixes, QuickShift and Wet World off.
# expect-log: Elevation.dll turned off for the next start
# expect-log: OTH.PebbleMultiplier.dll turned off for the next start
# expect-log: QuickShift.dll turned on for the next start
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
# With the mouse, a MelonLoader mod.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod6
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Elevation
wait until 1 ui.OTH.ModSettings/Content/Settings/Row0/Label.text Mod activé
wait until 1 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
mouse 0.5 OTH.ModSettings/Content/Settings/Row0/Value
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Non
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod6/State.text désactivé au prochain démarrage
ui OTH.ModSettings/Content/Description
screenshot r6-e8-off
# On the pad, a BepInEx plugin: the selection starts on its setting, the switch is above.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod14
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Pebble Multiplier
pad buttonSouth
wait seconds 0.3
pad dpadUp
wait seconds 0.3
pad dpadLeft
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Non
# Neither the panel nor MelonBridge has a switch.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod11
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Mod Settings
ui OTH.ModSettings/Content/Settings/Row0
mouse 0.5 OTH.ModSettings/Content/Mods/Mod10
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text MelonBridge
wait until 1 ui.OTH.ModSettings/Content/Settings/Row0.active false
wait until 1 ui.OTH.ModSettings/Content/Settings/Empty.active true
screenshot r6-e8-none
# The 4Runner on, which needs OTH Mod Manager, off: the panel asks, then turns both on.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text 4Runner (4th gen)
mouse 0.5 OTH.ModSettings/Content/Settings/Row0/Value
wait until 3 ui.OTH.ModSettings/Content/Description/Name.text Activer 4Runner (4th gen) ?
ui OTH.ModSettings/Content/Description
screenshot r6-e8-needs
key Enter
wait until 3 ui.OTH.ModSettings/Content/Mods/Mod18/State.text activé au prochain démarrage
# Off and on again, what it needs being on: no question.
mouse 0.5 OTH.ModSettings/Content/Settings/Row0/Value
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Non
screenshot r6-e8-disabled
mouse 0.5 OTH.ModSettings/Content/Settings/Row0/Value
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
# Then the other way: with the 4Runner on, turning OTH Mod Manager off asks first. Four lines below the last one shown, the
# list scrolls by four: from here on the 4Runner is Mod14.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text 4Runner (4th gen)
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text Accessory Editor
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text Baja Bug
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text Gunther's Performance Plus
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text OTH Mod Manager
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod18/State.text activé au prochain démarrage
wait until 1 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
mouse 0.5 OTH.ModSettings/Content/Settings/Row0/Value
wait until 3 ui.OTH.ModSettings/Content/Description/Name.text Désactiver OTH Mod Manager ?
ui OTH.ModSettings/Content/Description
screenshot r6-e8-question
key Escape
wait seconds 0.3
wait until 1 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
# The 4Runner off, nothing needs OTH Mod Manager any more: it goes off without a question, and both are as the players have them.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod14
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text 4Runner (4th gen)
mouse 0.5 OTH.ModSettings/Content/Settings/Row0/Value
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Non
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text OTH Mod Manager
mouse 0.5 OTH.ModSettings/Content/Settings/Row0/Value
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Non
# Back as it was at the start: the line that says what the next start changes is gone.
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod18/State.active false
# QuickShift, below the list's end.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait seconds 0.15
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text OTHCarStats
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text Over the Hill Unlimited
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text Performance Fixes
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text QuickShift
key Enter
wait seconds 0.3
key Enter
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
screenshot r6-e8-on
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
# Opened again, what was turned on is still listed.
key F9
wait until 5 ui.OTH.ModSettings/Content/Mod.Name.text QuickShift
wait until 1 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
