# v0.2.0: the game quits with the panel open, a value just changed. game.py quits it after the last line: the run passes when
# the game closes by itself. Read by hand, its line "mods' settings put back" names oth.pebblemultiplier.cfg: the change was written.
# Run it alone with `uv run tools/game.py run tests/e2e/v020-quit-open.cmd`. It needs the multiplier at 2
# and ModConfigurator on, which counts in the list's lines.
# expect-log: Multiplier changed: x2 -> x3
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod12
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Pebble Multiplier
key Enter
wait seconds 0.3
key RightArrow
wait until 3 ui.OTH.ModSettings/Content/Settings/Row1/Value.text 3
