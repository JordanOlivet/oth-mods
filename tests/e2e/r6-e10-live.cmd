# R-6 E.10: a setting of Garage Statistics changed in the panel over the mechanic menu redraws the card at once.
# Run it with `uv run tools/game.py run tests/e2e/r6-e10-live.cmd`: game.py puts the settings back.
# It needs the game in French, the units metric and the developer's save: the garage opens on the Brick, 1600 kg, and the car
# driven is the Blast Wagon, 2800 kg. The panel takes the menu's selection, so the card shows the car driven while it is open,
# and the highlighted one again once it is closed. It buys nothing and does not reach play.
# expect-log: Changed Garage Statistics: Card/Units: Metric -> Imperial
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
wait until 3 ui.OTH.GarageStatistics.Card/Content/Row.Weight.Value.text 1600 kg
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod5
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Garage Statistics
wait until 3 ui.OTH.GarageStatistics.Card/Content/Row.Weight.Value.text 2800 kg
mouse 0.5 OTH.ModSettings/Content/Settings/Row3/Right
wait until 3 ui.OTH.ModSettings/Content/Settings/Row3/Value.text Impériales
wait seconds 1
wait until 3 ui.OTH.GarageStatistics.Card/Content/Row.Weight.Value.text 6173 lb
screenshot r6-e10-live
key F9
wait until 3 ui.OTH.ModSettings.active false
wait until 3 ui.OTH.GarageStatistics.Card/Content/Row.Weight.Value.text 3527 lb
wait seconds 0.5
key Escape
wait until 30 merchant.open false
