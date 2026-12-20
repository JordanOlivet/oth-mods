# R-7 E.8: the comparison (F7), the tabs and the keyboard's hints (F10), the compare car remembered (F12), checked without the
# user. Run it with `uv run tools/game.py run tests/e2e/e8-compare.cmd` with OTHCarStats renamed *_disabled. The game is driven
# to the garage as in e7-parts.cmd, where the car list opens on its first car. The footer shows the keyboard's hints. The next
# car key turns the comparison on with the first car by id; then the car highlighted shows in stock form (CompareStockVsStock),
# with the comparison row, the compared column and the bars' markers. The Driving tab drops the Performance body until E.9. The
# compare key turns the comparison off, then on again with the same car; closing the menu writes it to the settings.
# No key here writes to the save. Evidence: the replies, the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: Card controls - keyboard: tabs Digit1/Digit2, compare C, car Comma/Period
# expect-log: Card shows .+ \(stock\) .+ compared with .+ PI \d+ [DCBAS]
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
# A key cap shows the keyboard layout's name of the key: "&" for Digit1 on an AZERTY keyboard, "1" on a QWERTY one.
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.Tabs.Label.text Tabs
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.Car.Cap1.Label.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists false
screenshot e8-hints
key Period
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists true
wait seconds 1
ui OTH.GarageStatistics.Card
screenshot e8-compare
key Period
wait seconds 1
ui OTH.GarageStatistics.Card/Content/Compare.Name
key Comma
wait seconds 1
ui OTH.GarageStatistics.Card/Content/Compare.Name
key Digit2
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists false
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists true
wait seconds 1
screenshot e8-driving
key Digit1
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
key C
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists false
key C
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists true
ui OTH.GarageStatistics.Card/Content/Compare.Name
key Escape
wait until 30 merchant.open false
state
