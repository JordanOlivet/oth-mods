# R-8, E.3: Performance Tuning's settings moved in the panel while a map is on, read back in the game, then given back.
# Run it with `uv run tools/game.py run tests/e2e/r8-e3-live.cmd`, Performance Fixes off, the game in French at Ultra with
# the upscaler in Balanced on a 3840x2019 window, and the mod's settings at their defaults. It reaches play: game.py puts the save back.
# expect-log: Performance Tuning 0.1.0 loaded in game .*: internal resolution 0.94, full grass distance 70 m, LOD bias 1.5
# expect-log: Full grass distance: 200 -> 70 m, the game's is 200
# expect-log: Full grass distance: \d+ -> 200 m, the game's is 200
# expect-log: LOD bias: 2 -> 1.5 at quality level 4, the game's is 2
# expect-log: LOD bias: [\d.]+ -> 2 at quality level 4, the game's is 2
# expect-log: Internal resolution: Balanced starts from
# expect-log: Internal resolution: Balanced keeps the game's
wait until 120 topState StateMainMenu
wait seconds 2
pad device xbox
click Button - Singleplayer
wait until 30 topState StateRegionSelectionMenu
click RegionSelectionMenu(Clone)/Viewport/#0
wait until 30 topState StateAreaSelectionMenu
click AreaSelectionMenu(Clone)/Viewport/#0
wait until 180 topState StateLobbyMenu
wait seconds 3
pad buttonSouth
wait until 10 topState StateMapScreen
wait seconds 1
pad buttonSouth
wait until 40 topState StateGame
wait seconds 6
graphics
key F9
wait until 5 ui.OTH.ModSettings.active true
key F3
wait seconds 0.3
type performance tuning
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Label.text Performance Tuning
wait until 1 ui.OTH.ModSettings/Content/Settings/Row1/Label.text Résolution interne
wait until 1 ui.OTH.ModSettings/Content/Settings/Row2/Label.text Distance d'herbe dense (m)
wait until 1 ui.OTH.ModSettings/Content/Settings/Row3/Label.text Détail au loin
key Enter
wait seconds 0.3
screenshot r8-panel
pad dpadRight 3
wait until 3 ui.OTH.ModSettings/Content/Settings/Row1/Value.text 1
key DownArrow
wait seconds 0.3
pad dpadRight 5
wait until 3 ui.OTH.ModSettings/Content/Settings/Row2/Value.text 200
key DownArrow
wait seconds 0.3
pad dpadLeft 1
wait seconds 1.5
graphics
pad dpadRight 5
wait until 3 ui.OTH.ModSettings/Content/Settings/Row3/Value.text 2
key F9
wait until 3 ui.OTH.ModSettings.active false
# Everything given back: the game's own 200, 2 and the mode's size.
wait until 5 graphics.grass.thinningFrom 200
wait until 5 graphics.lodBias 2
wait until 5 graphics.upscaler.input 2258x1187
