# R-7 E.7: parts, checked without the user. Run it with `uv run tools/game.py run tests/e2e/e7-parts.cmd` with OTHCarStats
# renamed *_disabled. The game is driven to the garage as in e6-card.cmd. On the car selection screen the card follows the
# highlighted car (F6): the list's first car at the opening, then the next one. On the performance upgrades the first part is
# highlighted and the card previews it on the live car (F5). Then the refresh after a part is equipped (F14): the lower engine
# stage, then the one the car carried, so the save ends as it began. Each Enter stands behind guards, since a failed command
# ends the file (ADR-016): the part the game names, the action Enter plays, the card's PI. The guards name this save's parts
# in the game's French: on another save or language the file stops before its first Enter. Should it stop between the two
# equips, the engine stays at stage 2: restore the save from the zip `launch` printed (journal, E.7a).
# Evidence: the replies, the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: Merchant menu hooks installed: 12
# expect-log: Part-change hooks installed: 2/2
# expect-log: Mounted parts of \w+ in the inventory: .+\[Primary\]
# expect-log: Card shows .+ \(\w+ (owned|not owned).*\): PI \d+ [DCBAS]
# expect-log: Card shows .+ \(\w+ live via .+, preview of \w+\): PI \d+ [DCBAS], bars [\d/]+, preview PI \d+ [DCBAS]
# expect-log: Card shows .+ \(\w+ live\+delta via .+\): PI \d+ [DCBAS]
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
wait until 5 ui.MerchantMenu(Clone)/DescriptionPanel/TitlePanel/TitleText.text Moteur stage 2
wait until 5 ui.MerchantMenu(Clone)/LabelsGroup/Equip/Text.text Équiper
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PI.text 842
key Enter
wait until 5 ui.MerchantMenu(Clone)/LabelsGroup/Equip/Text.text Retirer
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PI.text 785
# An arrow pressed within a second of an equip undid it (journal, E.7a).
wait seconds 2
ui OTH.GarageStatistics.Card
screenshot e7-equipped
key RightArrow
wait until 5 ui.MerchantMenu(Clone)/DescriptionPanel/TitlePanel/TitleText.text Moteur stage 3
wait until 5 ui.MerchantMenu(Clone)/LabelsGroup/Equip/Text.text Équiper
key Enter
wait until 5 ui.MerchantMenu(Clone)/LabelsGroup/Equip/Text.text Retirer
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PI.text 842
wait seconds 2
ui OTH.GarageStatistics.Card
key Escape
wait until 30 merchant.open false
state
