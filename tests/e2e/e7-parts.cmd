# R-7 E.7: parts, checked without the user. Run it with `uv run tools/game.py run tests/e2e/e7-parts.cmd` with OTHCarStats
# renamed *_disabled. The game is driven to the garage as in e6-card.cmd. On the car selection screen the card follows the
# highlighted car (F6): the list's first car at the opening, then the next one. On the performance upgrades the first part is
# highlighted and the card previews it on the live car (F5). The refresh after a part is equipped (F14) is not in this file:
# a failed command does not stop the file, so a wrong highlight would equip the wrong part in the user's save (journal, E.7).
# Evidence: the replies, the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: Merchant menu hooks installed: 12
# expect-log: Part-change hooks installed: 2/2
# expect-log: Mounted parts of \w+ in the inventory: .+\[Primary\]
# expect-log: Card shows .+ \(\w+ (owned|not owned).*\): PI \d+ [DCBAS]
# expect-log: Card shows .+ \(\w+ live via .+, preview of \w+\): PI \d+ [DCBAS], bars [\d/]+, preview PI \d+ [DCBAS]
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
screenshot e7-car-first
key RightArrow
wait seconds 1
ui OTH.GarageStatistics.Card
screenshot e7-car-next
key E
wait seconds 2
key E
wait seconds 2
state
ui OTH.GarageStatistics.Card
screenshot e7-preview
key Escape
wait until 30 merchant.open false
state
