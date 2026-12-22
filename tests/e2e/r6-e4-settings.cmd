# R-6 E.4: a MelonLoader setting (Better Shadows) and a BepInEx one (OTH.PebbleMultiplier) changed in the panel and saved.
# Run it with `uv run tools/game.py run tests/e2e/r6-e4-settings.cmd`: game.py puts the settings back and names the files that had changed.
# It needs both mods, Better Shadows' sun shadows above 1024 and the multiplier below its maximum.
# expect-log: Changed Better Shadows: BetterShadows/SunShadowResolution: \d+ -> \d+
# expect-log: Changed OTH.PebbleMultiplier: .*: \S+ -> \S+
wait until 120 topState StateMainMenu
wait seconds 2
pad device xbox
key F9
wait until 5 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
pad dpadRight
wait seconds 0.3
pad dpadDown
wait seconds 0.3
pad dpadLeft
wait seconds 1.5
ui OTH.ModSettings/Content/Settings/Row2
# Eleven mods down with the players' mods installed on 2026-12-22.
pad buttonEast
wait seconds 0.3
pad dpadDown
wait seconds 0.15
pad dpadDown
wait seconds 0.15
pad dpadDown
wait seconds 0.15
pad dpadDown
wait seconds 0.15
pad dpadDown
wait seconds 0.15
pad dpadDown
wait seconds 0.15
pad dpadDown
wait seconds 0.15
pad dpadDown
wait seconds 0.15
pad dpadDown
wait seconds 0.15
pad dpadDown
wait seconds 0.15
pad dpadDown
wait seconds 0.15
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text OTH.PebbleMultiplier
pad dpadRight
wait seconds 0.3
pad dpadRight
wait seconds 1.5
screenshot r6-pebble
ui OTH.ModSettings/Content/Settings/Row1
# The hints follow the pad's family: the virtual PlayStation pad has no d-pad in CoDriver, its buttons are enough.
pad device playstation
pad buttonEast
wait seconds 0.3
pad buttonSouth
wait seconds 0.3
screenshot r6-playstation
pad buttonEast
wait seconds 0.3
pad buttonEast
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
