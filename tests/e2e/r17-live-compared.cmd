# R-17: the car being driven, once the compared one, keeps the index it has alone: it is read from the car, not from its parts.
# Run it with `uv run tools/game.py run tests/e2e/r17-live-compared.cmd`. It needs `LastCompareCarId` to be the live car's id in
# `oth.garagestatistics.cfg`, and this save's index of that car, 842. On the upgrades, C compares again with the remembered car,
# which is the one shown and says so; over the car list the first car shows against it. No key here writes to the save.
# expect-log: Card shows .+ live via .+, the compared car
# expect-log: Card shows .+ owned.+ compared with .+ PI 842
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
key E
wait seconds 2
key E
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PI.text 842
key C
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Self.exists true
wait seconds 1
screenshot r17-self
key Q
wait seconds 2
key Q
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.PI.text 842
wait seconds 1
screenshot r17-live-compared
