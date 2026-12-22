# v0.2.0: the hold time of Garage Statistics' pad buttons, changed in the panel over the mechanic menu, applies at once.
# Run it with `uv run tools/game.py run tests/e2e/v020-hold-time.cmd`: game.py puts the settings back.
# It needs the game in French, the hold time at its default, 0.5 s, and the marker not pinned. Held 1 s, the right stick pins the
# marker before the change, and only switches the tab after it. It reaches play, so the game saves
# the profile, which game.py puts back (ADR-023).
# expect-log: Changed Garage Statistics: Pad/HoldSeconds: 0[.,]5 -> 2
wait until 120 topState StateMainMenu
click Button - Singleplayer
wait until 30 topState StateRegionSelectionMenu
click RegionSelectionMenu(Clone)/Viewport/#0
wait until 30 topState StateAreaSelectionMenu
click AreaSelectionMenu(Clone)/Viewport/#0
wait until 180 topState StateLobbyMenu
# The lobby takes its input once its screen is shown.
wait seconds 2
key F
wait until 60 merchant.open true
wait seconds 3
wait until 10 ui.OTH.GarageStatistics.Card.active true
# The marker shows on the live car only: the performance upgrades show it.
key E
wait seconds 2
key E
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PIChange.exists true
pad device xbox
pad rightStickButton 1
wait until 5 ui.OTH.GarageStatistics.CogMarker.active true
wait until 1 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
pad rightStickButton 1
wait until 5 ui.OTH.GarageStatistics.CogMarker.active false
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod5
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Garage Statistics
key Enter
wait seconds 0.3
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
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
wait until 2 ui.OTH.ModSettings/Content/Description/Name.text Durée d'un appui maintenu (s)
key Enter
wait seconds 0.3
type 2
key Enter
wait seconds 0.3
screenshot v020-hold
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
pad rightStickButton 1
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Heading.Tip.text TIP-OVER ANGLES (STATIC)
pad rightStickButton
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
pad rightStickButton 2.5
wait until 5 ui.OTH.GarageStatistics.CogMarker.active true
wait until 1 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
pad rightStickButton 2.5
wait until 5 ui.OTH.GarageStatistics.CogMarker.active false
key Escape
wait until 30 merchant.open false
