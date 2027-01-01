# R-7 E.8, R-17: the comparison (F7), the tab key and the keyboard's hints (F10), the compared car remembered (F12), checked
# without the user. Run it with `uv run tools/game.py run tests/e2e/e8-compare.cmd` with OTHCarStats renamed *_disabled. The
# game is driven to the garage as in e7-parts.cmd, where the car list opens on its first car. The footer shows the keyboard's
# hints. C pins the first car, which then says so; the next car shows against it, with the comparison row, the compared column
# and the bars' markers; C pins that one instead, C again on it stops. Pinned once more, it shows against the live car on the
# upgrades, where C stops the comparison and starts it again with the same car. V switches the tab. Closing the menu writes the
# car to the settings. No key here writes to the save.
# Evidence: the replies, the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: Card controls - keyboard: tab V, compare C, CoG marker B
# expect-log: Card shows .+ compared with .+ PI \d+ [DCBAS]
# expect-log: Card shows .+, the compared car
# expect-log: Card shows .+ live via .+ compared with .+
# expect-log: Card shows .+ compared with .+, Driving tab
# expect-log: Compare car at the menu's close: '\w+', comparison on
# expect-log: Update cost in the mechanic menu: \d+ frames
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
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.SwitchTab.Label.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.SwitchTab.Cap.Label.text V
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists false
screenshot e8-hints
key C
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Self.exists true
wait seconds 1
screenshot e8-pinned
key RightArrow
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists true
wait seconds 1
ui OTH.GarageStatistics.Card
screenshot e8-compare
key C
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Self.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists false
key C
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Self.exists false
key C
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Self.exists true
key E
wait seconds 2
key E
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists true
wait seconds 1
screenshot e8-preview
key C
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists false
key C
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists true
key V
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists false
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists true
wait seconds 1
screenshot e8-driving
key V
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
key Escape
wait until 30 merchant.open false
state
