# R-6 E.11: the game's own A prompts behind the panel of OTH.ModSettings, on the virtual pad. Run it with
# `uv run tools/game.py run tests/e2e/r6-e11-prompts.cmd`. In the lobby, A opens the map; at the cabin the car starts from, the
# game may show an A prompt too. With the panel open, A goes into the mod's settings and the game under it stays where it is; the
# panel closed, the same press in the lobby opens the map, which proves the game listened to A on that screen.
# It changes no setting; it reaches play, so the game saves the profile, which game.py puts back (ADR-023).
# expect-log: Panel opened over StateLobbyMenu
# expect-log: Panel opened over StateGame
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
screenshot r6-e11-lobby
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.5
pad buttonSouth
wait seconds 1
wait until 1 topState StateLobbyMenu
wait until 1 ui.OTH.ModSettings.active true
screenshot r6-e11-lobby-panel
pad buttonEast
wait seconds 0.3
pad buttonEast
wait until 3 ui.OTH.ModSettings.active false
wait seconds 1
wait until 1 topState StateLobbyMenu
pad buttonSouth
wait until 10 topState StateMapScreen
wait seconds 1
pad buttonSouth
wait until 40 topState StateGame
wait seconds 4
screenshot r6-e11-play
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.5
pad buttonSouth
wait seconds 1
wait until 1 topState StateGame
wait until 1 ui.OTH.ModSettings.active true
screenshot r6-e11-play-panel
pad buttonEast
wait seconds 0.3
pad buttonEast
wait until 3 ui.OTH.ModSettings.active false
wait seconds 1
wait until 1 topState StateGame
