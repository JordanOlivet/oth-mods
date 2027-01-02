# R-11: a refund from Upgrade Refund goes through OTH.PebbleMultiplier, checked without the user. Run it with
# `uv run tools/game.py run tests/e2e/r11-refund.cmd`, Upgrade Refund installed and the multiplier at 2 or more: at 1 the
# refund is the mod's own, no "Pebbles" line is written and the run fails, which is the counterpart.
# The game is driven to the performance upgrades as in e7-parts.cmd. The mod refunds only an owned, unmounted part, the
# highest stage first: the lower engine stage is equipped, the one taken off is refunded (F8), then bought back with Enter.
# The parts end as they began, the balance does not; game.py puts the save back once the game closed (ADR-023). The guards
# name this save's parts in the game's French: on another save or language the file stops before its first Enter.
# Evidence: the balance in the replies (Scarabs), the captures in BepInEx/codriver/shots/, and these log lines.
# expect-log: Pebbles \+\d+ x\d+ = \+\d+
# expect-log: \[Refund\] Refunded \d+ Pebbles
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
key E
wait seconds 2
key E
wait seconds 2
wait until 5 ui.MerchantMenu(Clone)/DescriptionPanel/TitlePanel/TitleText.text Moteur stage 2
wait until 5 ui.MerchantMenu(Clone)/LabelsGroup/Equip/Text.text Équiper
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PI.text 842
key Enter
wait until 5 ui.MerchantMenu(Clone)/LabelsGroup/Equip/Text.text Retirer
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PI.text 785
# An arrow pressed within a second of an equip undid it (journal 2026-12-19-r7-othcarstats, E.7a).
wait seconds 2
key RightArrow
wait until 5 ui.MerchantMenu(Clone)/DescriptionPanel/TitlePanel/TitleText.text Moteur stage 3
wait until 5 ui.MerchantMenu(Clone)/LabelsGroup/Equip/Text.text Équiper
ui MerchantMenu(Clone)/Scarabs/Content/CurrentAmountText
key F8
wait seconds 2
ui MerchantMenu(Clone)/Scarabs/Content/CurrentAmountText
screenshot r11-refunded
wait until 5 ui.MerchantMenu(Clone)/DescriptionPanel/TitlePanel/TitleText.text Moteur stage 3
key Enter
wait until 5 ui.MerchantMenu(Clone)/LabelsGroup/Equip/Text.text Retirer
wait until 5 ui.OTH.GarageStatistics.Card/Content/Header.PI.text 842
wait seconds 2
ui MerchantMenu(Clone)/Scarabs/Content/CurrentAmountText
screenshot r11-bought-back
key Escape
wait until 30 merchant.open false
