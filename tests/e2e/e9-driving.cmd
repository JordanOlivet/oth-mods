# R-7 E.9: the Driving tab and its side-view schematic (F8), checked without the user. Run it with
# `uv run tools/game.py run tests/e2e/e9-driving.cmd` with OTHCarStats renamed *_disabled. The game is driven to the garage as in
# e8-compare.cmd, where the car list opens on its first car. The Driving tab shows the schematic, the tip-over angles, the gear
# chips and the driving rows. The next car key turns the comparison on: the rows narrow, a compared column and the compared
# speeds on the chips show. With the comparison off again, the performance upgrades preview their first part on the live car,
# the Driving tab kept: a chip whose speed changes reads "N → M". No key here writes to the save.
# Evidence: the replies, the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: Drawn sprites made: Body 26 px, Cab 16 px, Wheel 64 px, Cog 64 px
# expect-log: Card shows .+ \(stock\) .+ compared with .+, Driving tab
# expect-log: Card shows .+ live via .+, preview of \w+\): PI \d+ [DCBAS], .+, Driving tab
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
key Digit2
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Heading.Tip.text TIP-OVER ANGLES (STATIC)
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists false
wait until 5 ui.OTH.GarageStatistics.Card/Content/Schematic.Body.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Schematic.Cog.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Schematic.Front.text FRONT →
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Gear.1H.Label.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Winch.Name.text Winch
wait seconds 1
ui OTH.GarageStatistics.Card
screenshot e9-driving
key Period
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Heading.Tip.exists true
wait seconds 1
ui OTH.GarageStatistics.Card
screenshot e9-compare
key C
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists false
key E
wait seconds 2
key E
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PIChange.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Heading.Gears.exists true
wait seconds 1
ui OTH.GarageStatistics.Card
screenshot e9-preview
key Escape
wait until 30 merchant.open false
state
