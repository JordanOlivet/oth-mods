# R-7 E.10: the center-of-gravity marker over the live car (F9) and its state remembered (F12), checked without the user. Run it
# with `uv run tools/game.py run tests/e2e/e10-marker.cmd` with OTHCarStats renamed *_disabled and CogMarkerPinned false. The game
# is driven to the garage as in e9-driving.cmd, where the car list opens on a car that is not the live one: no hint there, and B
# does nothing. The performance upgrades show the live car: the marker stays off on the Driving tab until B turns it on, over the
# garage's copy of the car, and the suspension lift two rows down previews its CoG height in the tag. It stays on the Performance
# tab; its state is written at the menu's close, read again at the next opening, and B turns it off before the last close. No key
# here writes to the save.
# Evidence: the replies, the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: CoG marker camera: '.+' for the car's layer \d+, among '.+' \(depth .+, usable, sees the layer
# expect-log: CoG marker shows over the garage's copy '.+' through camera '.+': tag on the (left|right), \d+ dash\(es\) to the ground
# expect-log: Card shows .+ live via .+, preview of SuspensionLift_stage_\d\): .+, Driving tab
# expect-log: CoG marker turned on
# expect-log: Compare car at the menu's close: '.*', comparison (on|off), CoG marker on, written to the settings
# expect-log: CoG marker turned off
# expect-log: Compare car at the menu's close: '.*', comparison (on|off), CoG marker off, written to the settings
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
wait until 1 ui.OTH.GarageStatistics.Card/Content/Footer.CogMarker.Label.exists false
key V
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Heading.Tip.exists true
key B
wait seconds 1
wait until 1 ui.OTH.GarageStatistics.CogMarker.exists false
key E
wait seconds 2
key E
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PI.Preview.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.CogMarker.Label.exists true
wait seconds 1
wait until 1 ui.OTH.GarageStatistics.CogMarker.exists false
key B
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
key V
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
wait seconds 1
wait until 1 ui.OTH.GarageStatistics.CogMarker.active true
screenshot e10-performance
key Escape
wait until 30 merchant.open false
wait until 5 ui.OTH.GarageStatistics.CogMarker.exists false
wait seconds 2
key F
wait until 60 merchant.open true
wait seconds 3
wait until 10 ui.OTH.GarageStatistics.Card.active true
# The marker is on, and the card shows a car that is not the live one.
wait seconds 1
wait until 1 ui.OTH.GarageStatistics.CogMarker.exists false
wait until 1 ui.OTH.GarageStatistics.Card/Content/Footer.CogMarker.Label.exists false
key E
wait seconds 2
key E
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PI.Preview.exists true
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.exists true
wait until 5 ui.OTH.GarageStatistics.CogMarker.active true
key B
wait until 5 ui.OTH.GarageStatistics.CogMarker.active false
key Escape
wait until 30 merchant.open false
state
