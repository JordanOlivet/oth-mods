# R-7 E.6: the performance card on the live car, checked without the user. Run it with `uv run tools/game.py run tests/e2e/e6-card.cmd`
# with OTHCarStats renamed *_disabled. The game is driven to the garage as in e5a-scale-alone.cmd; the card is read with `ui` and
# captured on the car selection screen, then on the next two sub-menus (the game's tab key E), then the menu is closed.
# Evidence: the replies (the card's texts), the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: Merchant menu hooks installed: 12
# expect-log: Card built under 'MerchantMenu\(Clone\)'
# expect-log: Card shows .+ \(.+ live via .+\): PI \d+ [DCBAS], bars \d+/\d+/\d+/\d+/\d+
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
state
wait until 10 ui.OTH.GarageStatistics.Card.active true
ui OTH.GarageStatistics.Card
screenshot e6-card-select-vehicle
key E
wait seconds 3
state
ui OTH.GarageStatistics.Card
screenshot e6-card-next-tab
key E
wait seconds 3
state
ui OTH.GarageStatistics.Card
key Escape
wait until 30 merchant.open false
state
