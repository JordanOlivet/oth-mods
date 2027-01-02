# R-6 E.9, second start: see r6-e9-1-on.cmd. The completing file's names, steps and choices on the pages of the players' mods;
# It needs OTH Mod Manager on, which the players turned off on 2027-01-02: rename OTH.Core.dll_disabled for the run.
# the captures show whether each name fits its line.
# expect-log: Every setting the completing file names for a loaded mod exists
# expect-log: Settings read: .*Over the Hill Unlimited \d+, .*Performance Fixes \d+, .*QuickShift \d+, .*Wet World \d+
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
# Better Shadows
mouse 0.5 OTH.ModSettings/Content/Mods/Mod4
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Ombres améliorées
screenshot r6-e9-1
ui OTH.ModSettings/Content
# Dynamic Weather
mouse 0.5 OTH.ModSettings/Content/Mods/Mod5
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Dynamic Weather
wait until 1 ui.OTH.ModSettings/Content/Settings/Row3/Label.text Rythme des changements
screenshot r6-e9-2
ui OTH.ModSettings/Content
key Enter
wait seconds 0.2
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key Enter
wait seconds 0.3
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
screenshot r6-e9-2-end
ui OTH.ModSettings/Content
key Escape
wait seconds 0.2
# Elevation
mouse 0.5 OTH.ModSettings/Content/Mods/Mod6
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Elevation
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Décalage horizontal
screenshot r6-e9-3
ui OTH.ModSettings/Content
# Fast Travel
mouse 0.5 OTH.ModSettings/Content/Mods/Mod7
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Fast Travel
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Voyage rapide
screenshot r6-e9-4
ui OTH.ModSettings/Content
# Improved Engine Sounds
mouse 0.5 OTH.ModSettings/Content/Mods/Mod9
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Improved Engine Sounds
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Sons améliorés
screenshot r6-e9-6
ui OTH.ModSettings/Content
key Enter
wait seconds 0.2
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
screenshot r6-e9-6-end
ui OTH.ModSettings/Content
key Escape
wait seconds 0.2
# ModConfigurator
mouse 0.5 OTH.ModSettings/Content/Mods/Mod12
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text ModConfigurator
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Touches dans les Commandes
screenshot r6-e9-9
ui OTH.ModSettings/Content
# Over the Hill Unlimited
mouse 0.5 OTH.ModSettings/Content/Mods/Mod15
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Over the Hill Unlimited
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Nombre maximal de joueurs
screenshot r6-e9-12
ui OTH.ModSettings/Content
# Performance Fixes
mouse 0.5 OTH.ModSettings/Content/Mods/Mod17
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Performance Fixes
ui OTH.ModSettings/Content/Settings/Row1
screenshot r6-e9-14
ui OTH.ModSettings/Content
key Enter
wait seconds 0.2
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
screenshot r6-e9-14-end
ui OTH.ModSettings/Content
key Escape
wait seconds 0.2
# QuickShift, below the last line shown: the list scrolls from here on.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait seconds 0.15
key DownArrow
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text QuickShift
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Passage de vitesse rapide
screenshot r6-e9-15
ui OTH.ModSettings/Content
# Wet World
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Wet World
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Label.text La pluie mouille le monde
screenshot r6-e9-17
ui OTH.ModSettings/Content
key Enter
wait seconds 0.2
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
key DownArrow
wait seconds 0.1
screenshot r6-e9-17-end
ui OTH.ModSettings/Content
key Escape
wait seconds 0.2
# Winters' menu
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait seconds 0.15
key DownArrow
wait seconds 0.15
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Winters' menu
wait until 1 ui.OTH.ModSettings/Content/Settings/Row0/Label.text Ouvrir le menu
screenshot r6-e9-18
ui OTH.ModSettings/Content
# A distance stops at 0, its only bound: one step below 0 leaves it there.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod0
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
key Enter
wait seconds 0.2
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
wait until 1 ui.OTH.ModSettings/Content/Description/Name.text Début des ombres des phares (m)
key LeftArrow
wait seconds 0.3
wait until 1 ui.OTH.ModSettings/Content/Settings/Row7/Value.text 0
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
