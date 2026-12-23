# R-21: the search, the favorites and the settings that differ from their default, over the main menu, at the keyboard and on the pad.
# Run it with the second start, which reads the favorite back: `uv run tools/game.py run tests/e2e/r21-1-views.cmd tests/e2e/r21-2-kept.cmd`:
# game.py puts the settings back. They need the game in French, Better Shadows first among the mods, and no favorite yet.
# expect-log: Favorites kept: 1
# expect-log: Favorites kept: 0
# expect-log: Update cost with the panel open
wait until 120 topState StateMainMenu
wait seconds 2
pad device xbox
key F9
wait until 5 ui.OTH.ModSettings/Content/Mod.Name.text Better Shadows
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod0/Label.text Recherche
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod1/Label.text Favoris
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod2/Label.text Modifiés
wait until 1 ui.OTH.ModSettings/Content/Mods/Mod3/Label.text Touches
# The search, from anywhere: without its accent, in any order.
key F3
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Recherche : |
wait until 3 ui.OTH.ModSettings/Content/Settings/Empty.active true
screenshot r21-empty-search
type phares debut
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Recherche : phares debut|
wait until 3 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Début des ombres des phares (m)
wait until 1 ui.OTH.ModSettings/Content/Settings/Row0/Label.text Better Shadows
wait until 1 ui.OTH.ModSettings/Content/Settings/Row2.active false
screenshot r21-typing
key Enter
wait seconds 0.3
# At its default, then a step above.
key Delete
wait seconds 0.3
key RightArrow
wait seconds 0.3
ui OTH.ModSettings/Content/Settings/Row1
# Marked at the keyboard, the mark taken off and put back on the pad.
key Insert
wait until 3 ui.OTH.ModSettings/Content/Settings/Row1/Star.active true
screenshot r21-found
pad leftStickButton
wait until 3 ui.OTH.ModSettings/Content/Settings/Row1/Star.active false
pad leftStickButton
wait until 3 ui.OTH.ModSettings/Content/Settings/Row1/Star.active true
# A search dropped leaves the one before, and the player where they were.
key F3
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Recherche : phares debut|
type zzz
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0.active false
screenshot r21-nothing
key Escape
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Recherche : phares debut
wait until 3 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Début des ombres des phares (m)
# The two views below, on the pad.
pad rightShoulder
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Favoris
wait until 3 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Début des ombres des phares (m)
wait until 1 ui.OTH.ModSettings/Content/Settings/Row2.active false
screenshot r21-favorites
pad rightShoulder
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Modifiés
wait seconds 0.3
ui OTH.ModSettings/Content/Settings
screenshot r21-modified
# X on the views' line resets nothing.
pad buttonEast
wait seconds 0.3
pad buttonWest
wait seconds 0.3
screenshot r21-no-mass-reset
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
# In the search again, the pad's A goes to what was found; Enter on its line types.
key F9
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Modifiés
pad dpadUp
wait seconds 0.2
pad dpadUp
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Recherche : phares debut
screenshot r21-search-line
key Enter
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Recherche : phares debut|
key Escape
wait seconds 0.3
pad buttonSouth
wait seconds 0.3
wait until 3 ui.OTH.ModSettings/Content/Description/Name.text Début des ombres des phares (m)
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
