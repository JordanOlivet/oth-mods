# R-7 E.10a (R-18): the card's pad controls (spec 4.10, 4.11) played on OTH.CoDriver's virtual pad, checked without the user.
# Run it with `uv run tools/game.py run tests/e2e/e10a-pad.cmd` with OTHCarStats renamed *_disabled and CogMarkerPinned false.
# The game is driven to the garage as in e10-marker.cmd. A virtual Xbox pad is added: its first R3 tap turns the footer to the
# pad's hints (Xbox set, the game's icons) and switches to the Driving tab, the next one back. A View tap pins the highlighted
# car as the compared one, another stops; with the next car highlighted, a View hold turns the comparison off. On the live car, the only
# one with that hint, an R3 hold shows the CoG marker, a second hold hides it. Then the pad becomes a PlayStation one and an R3 tap turns the hints to the PlayStation set. Only R3
# and View are pressed: no button here confirms anything, and no key or button writes to the save.
# Evidence: the replies, the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: Card hints now for the pad \(Xbox set\)
# expect-log: Card hints: the game's button icons found
# expect-log: CoG marker turned on
# expect-log: CoG marker turned off
# expect-log: Card hints now for the pad \(PlayStation set\)
# expect-log: Compare car at the menu's close: '.*', comparison off, CoG marker off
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
pad device xbox
pad rightStickButton
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Heading.Tip.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.SwitchTab.Cap.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.CompareOff.Label.exists false
wait seconds 1
wait until 1 ui.OTH.GarageStatistics.Card/Content/Footer.CogMarker.Label.exists false
ui OTH.GarageStatistics.Card/Content/Footer.SwitchTab.Cap
screenshot e10a-xbox-hints
pad rightStickButton
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
pad selectButton
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Self.exists true
pad selectButton
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Self.exists false
pad selectButton
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Self.exists true
key RightArrow
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists true
# The key made the keyboard the device used last: a tap on the pad brings its hints back, with the held one.
pad rightStickButton
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.CompareOff.Label.exists true
wait seconds 1
ui OTH.GarageStatistics.Card/Content/Compare.Name
screenshot e10a-compare
pad rightStickButton
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
pad selectButton 1
wait until 5 ui.OTH.GarageStatistics.Card/Content/Compare.Name.exists false
key E
wait seconds 2
key E
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PI.Preview.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
# Turned off, the marker is not made.
wait until 5 ui.OTH.GarageStatistics.CogMarker.exists false
pad rightStickButton 1
wait until 5 ui.OTH.GarageStatistics.CogMarker.active true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.CogMarker.Hold.exists true
wait seconds 1
screenshot e10a-marker
pad rightStickButton 1
wait until 5 ui.OTH.GarageStatistics.CogMarker.active false
pad device playstation
pad rightStickButton
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Heading.Tip.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.SwitchTab.Cap.exists true
wait seconds 1
ui OTH.GarageStatistics.Card/Content/Footer.SwitchTab.Cap
screenshot e10a-playstation-hints
key Escape
wait until 30 merchant.open false
state
