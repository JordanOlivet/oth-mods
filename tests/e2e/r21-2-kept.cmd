# R-21, second start: see r21-1-views.cmd. The favorite and the changed value are read back from their files.
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
mouse 0.5 OTH.ModSettings/Content/Mods/Mod1
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Favoris
wait until 3 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Début des ombres des phares (m)
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Star.active true
ui OTH.ModSettings/Content/Settings/Row1
# A click on the search's line types there.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod0
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Recherche : |
key Escape
wait seconds 0.3
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
