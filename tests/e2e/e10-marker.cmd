# R-7 E.10: the center-of-gravity marker over the live car (F9) and its pin remembered (F12), checked without the user. Run it
# with `uv run tools/game.py run tests/e2e/e10-marker.cmd` with OTHCarStats renamed *_disabled and CogMarkerPinned false. The game
# is driven to the garage as in e9-driving.cmd, where the car list opens on a car that is not the live one: no marker there, even
# on the Driving tab. The performance upgrades show the live car: on the Driving tab the marker shows over the garage's copy of
# it, and the suspension lift two rows down previews its CoG height in the tag. On the Performance tab it hides until B pins it;
# the pin is written at the menu's close, read again at the next opening, and taken off again before the last close. No key here
# writes to the save.
# Evidence: the replies, the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: CoG marker camera: '.+' for the car's layer \d+, among '.+' \(depth .+, usable, sees the layer
# expect-log: CoG marker shows over the garage's copy '.+' through camera '.+': tag on the (left|right), \d+ dash\(es\) to the ground
# expect-log: Card shows .+ live via .+, preview of SuspensionLift_stage_\d\): .+, Driving tab
# expect-log: CoG marker pinned
# expect-log: Compare car at the menu's close: '.*', comparison (on|off), CoG marker pinned, written to the settings
# expect-log: CoG marker unpinned
# expect-log: Compare car at the menu's close: '.*', comparison (on|off), CoG marker not pinned, written to the settings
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
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.PinCog.Label.text Pin CoG
key Digit2
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Heading.Tip.text TIP-OVER ANGLES (STATIC)
wait seconds 1
wait until 1 ui.OTH.GarageStatistics.CogMarker.exists false
key E
wait seconds 2
key E
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PIChange.exists true
wait until 5 ui.OTH.GarageStatistics.CogMarker.active true
wait until 5 ui.OTH.GarageStatistics.CogMarker/Icon.active true
wait until 5 ui.OTH.GarageStatistics.CogMarker/Line.Dash.0.active true
wait seconds 1
ui OTH.GarageStatistics.CogMarker
screenshot e10-marker
key DownArrow
wait seconds 1
key DownArrow
wait until 5 ui.MerchantMenu(Clone)/DescriptionPanel/TitlePanel/TitleText.text Suspension Stage 2
wait seconds 1
ui OTH.GarageStatistics.CogMarker
screenshot e10-lift
key Digit1
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
wait until 5 ui.OTH.GarageStatistics.CogMarker.active false
key B
wait until 5 ui.OTH.GarageStatistics.CogMarker.active true
wait seconds 1
screenshot e10-pinned
key Escape
wait until 30 merchant.open false
wait until 5 ui.OTH.GarageStatistics.CogMarker.exists false
wait seconds 2
key F
wait until 60 merchant.open true
wait seconds 3
wait until 10 ui.OTH.GarageStatistics.Card.active true
key E
wait seconds 2
key E
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PIChange.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
wait until 5 ui.OTH.GarageStatistics.CogMarker.active true
key B
wait until 5 ui.OTH.GarageStatistics.CogMarker.active false
key Escape
wait until 30 merchant.open false
state
