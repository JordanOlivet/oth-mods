# R-17: the card in an English game. Run it with `uv run tools/game.py run tests/e2e/r17-english.cmd`. It needs the game in
# French, five steps after English in the game's language list; game.py puts the game's settings back with the save.
# expect-log: Card shows .+, Driving tab
wait until 120 topState StateMainMenu
wait seconds 2
click Button - Settings
wait until 10 topState StateSettingsMenu
wait seconds 1
click LanguageButton
wait until 5 topState StateLanguageSettingsMenu
wait seconds 1
wait until 1 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text Français
key LeftArrow
wait until 5 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text Español - Latinoamérica
wait seconds 0.5
key LeftArrow
wait until 5 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text Deutsch
wait seconds 0.5
key LeftArrow
wait until 5 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text Nederlands
wait seconds 0.5
key LeftArrow
wait until 5 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text Italiano
wait seconds 0.5
key LeftArrow
wait until 5 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text English
wait seconds 1
key Escape
wait until 5 topState StateSettingsMenu
wait seconds 1
key Escape
wait until 5 topState StateMainMenu
wait seconds 1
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
wait until 5 ui.OTH.GarageStatistics.Card/Content/Bar.TopSpeed.Name.text Top Speed
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.SwitchTab.Label.text Switch tab
wait seconds 1
screenshot r17-english
key V
wait until 5 ui.OTH.GarageStatistics.Card/Content/Driving.Heading.Tip.text TIP-OVER ANGLES (STATIC)
wait seconds 1
screenshot r17-english-driving
# The live car has one more hint.
key E
wait seconds 2
key E
wait until 5 ui.OTH.GarageStatistics.Card/Content/Footer.CogMarker.Label.text CoG marker
wait seconds 1
screenshot r17-english-live
