# R-7 E.5a: E.5's stats scale checked without the user. Run it with `uv run tools/game.py run tests/e2e/e5a-scale-alone.cmd`:
# the game is launched, driven from the main menu to the lobby by clicks, the garage opened by its key (F), then closed.
# The evidence is OTH.GarageStatistics' scale line in BepInEx/LogOutput.log, with E.5's bounds (the time varies).
# expect-log: Stats scale built from 21/21 car\(s\) in [\d.]+ ms: top speed 14\.85\.\.36 km/h, power/weight 13\.36\.\.27\.43 kW/t, climb 32\.65\.\.55\.59 deg, handling 0\.15\.\.0\.71, offroad 0\.15\.\.1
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
