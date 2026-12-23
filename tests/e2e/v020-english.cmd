# v0.2.0: the panel in an English game: its own texts, and the mods' English names on the pages of the players' mods.
# Run it alone with `uv run tools/game.py run tests/e2e/v020-english.cmd`. It needs the game in French, five steps after English in the
# game's language list; the file puts French back at its end, and game.py the game's settings.
# The names are read in the replies and the captures. It needs ModConfigurator on, which counts in the list's lines.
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
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
# The three views of R-21, then the search typed, which changes no setting.
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod0/Label.text Search
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod1/Label.text Favorites
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod2/Label.text Modified
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod3/Label.text Keys
mouse 0.5 OTH.ModSettings/Content/Mods/Mod1
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Favorites
screenshot v021-english-favorites
ui OTH.ModSettings/Content
mouse 0.5 OTH.ModSettings/Content/Mods/Mod2
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Modified
screenshot v021-english-modified
ui OTH.ModSettings/Content
key F3
wait until 3 ui.OTH.ModSettings/Content/Settings/Empty.active true
screenshot v021-english-empty-search
ui OTH.ModSettings/Content
type headlight
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0.active true
screenshot v021-english-search
ui OTH.ModSettings/Content
type zzz
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0.active false
screenshot v021-english-nothing
key Enter
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod3
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Keys
screenshot v020-english-0
ui OTH.ModSettings/Content/Settings
mouse 0.5 OTH.ModSettings/Content/Mods/Mod4
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
wait until 1 ui.OTH.ModSettings/Content/Settings/Row0/Label.text Mod enabled
screenshot v020-english-1
ui OTH.ModSettings/Content/Settings
mouse 0.5 OTH.ModSettings/Content/Mods/Mod5
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Dynamic Weather
screenshot v020-english-2
ui OTH.ModSettings/Content/Settings
key Enter
wait seconds 0.3
pad dpadDown 5
wait seconds 0.3
screenshot v020-english-2-end
ui OTH.ModSettings/Content/Settings
key Escape
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod7
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Fast Travel
screenshot v020-english-4
ui OTH.ModSettings/Content/Settings
mouse 0.5 OTH.ModSettings/Content/Mods/Mod8
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Garage Statistics
screenshot v020-english-5
ui OTH.ModSettings/Content/Settings
key Enter
wait seconds 0.3
pad dpadDown 5
wait seconds 0.3
screenshot v020-english-5-end
ui OTH.ModSettings/Content/Settings
key Escape
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod9
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Improved Engine Sounds
screenshot v020-english-6
ui OTH.ModSettings/Content/Settings
key Enter
wait seconds 0.3
pad dpadDown 5
wait seconds 0.3
screenshot v020-english-6-end
ui OTH.ModSettings/Content/Settings
key Escape
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod11
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Mod Settings
screenshot v020-english-8
ui OTH.ModSettings/Content/Settings
mouse 0.5 OTH.ModSettings/Content/Mods/Mod15
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Pebble Multiplier
screenshot v020-english-12
ui OTH.ModSettings/Content/Settings
mouse 0.5 OTH.ModSettings/Content/Mods/Mod16
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Performance Fixes
screenshot v020-english-13
ui OTH.ModSettings/Content/Settings
key Enter
wait seconds 0.3
pad dpadDown 5
wait seconds 0.3
screenshot v020-english-13-end
ui OTH.ModSettings/Content/Settings
key Escape
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Wet World
screenshot v020-english-15
ui OTH.ModSettings/Content/Settings
key Enter
wait seconds 0.3
pad dpadDown 5
wait seconds 0.3
screenshot v020-english-15-end
ui OTH.ModSettings/Content/Settings
key Escape
wait seconds 0.3
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
click LanguageButton
wait until 5 topState StateLanguageSettingsMenu
wait seconds 1
key RightArrow
wait until 5 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text Italiano
wait seconds 0.5
key RightArrow
wait until 5 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text Nederlands
wait seconds 0.5
key RightArrow
wait until 5 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text Deutsch
wait seconds 0.5
key RightArrow
wait until 5 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text Español - Latinoamérica
wait seconds 0.5
key RightArrow
wait until 5 ui.LanguageSettingsMenu(Clone)/Content/Language/Content/RightColumn/OptionSelector/TextMask/CurrentChoiceLabel.text Français
wait seconds 1
key Escape
wait until 5 topState StateSettingsMenu
wait seconds 1
