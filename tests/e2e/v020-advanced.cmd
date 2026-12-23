# v0.2.0: the advanced settings unfolded, on the pages of the players' mods that have some; the captures show whether the names fit.
# Run it with `uv run tools/game.py run tests/e2e/v020-advanced.cmd`. It needs the game in French
# and ModConfigurator on, which counts in the list's lines. It changes no setting: each Enter waits for the fold's line.
wait until 120 topState StateMainMenu
wait seconds 2
pad device xbox
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod4
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
key Enter
wait seconds 0.3
pad dpadDown 5
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text + Avancé (1)
key Enter
wait seconds 0.3
pad dpadDown 1
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text Journal détaillé
screenshot v020-advanced-1
ui OTH.ModSettings/Content/Settings
ui OTH.ModSettings/Content/Description
key Escape
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod7
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Fast Travel
key Enter
wait seconds 0.3
pad dpadDown 5
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text + Avancé (1)
key Enter
wait seconds 0.3
pad dpadDown 1
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text Journal détaillé
screenshot v020-advanced-4
ui OTH.ModSettings/Content/Settings
ui OTH.ModSettings/Content/Description
key Escape
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod12
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text ModConfigurator
key Enter
wait seconds 0.3
pad dpadDown 5
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text + Avancé (1)
key Enter
wait seconds 0.3
pad dpadDown 1
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text Catégories cachées
screenshot v020-advanced-9
ui OTH.ModSettings/Content/Settings
ui OTH.ModSettings/Content/Description
key Escape
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod16
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Performance Fixes
key Enter
wait seconds 0.3
pad dpadDown 5
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text + Avancé (1)
key Enter
wait seconds 0.3
pad dpadDown 1
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text Terrain TessOnce (expérimental)
screenshot v020-advanced-13
ui OTH.ModSettings/Content/Settings
ui OTH.ModSettings/Content/Description
key Escape
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Wet World
key Enter
wait seconds 0.3
pad dpadDown 5
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text + Avancé (1)
key Enter
wait seconds 0.3
pad dpadDown 1
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text Journal détaillé
screenshot v020-advanced-15
ui OTH.ModSettings/Content/Settings
ui OTH.ModSettings/Content/Description
key Escape
wait seconds 0.3
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
