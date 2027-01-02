# R-6 E.9, first start: Over the Hill Unlimited, Performance Fixes, QuickShift and Wet World, off on the players' machines, turned on to read their settings.
# It needs OTH Mod Manager on, which the players turned off on 2027-01-02: rename OTH.Core.dll_disabled for the run.
# Run both files together: `uv run tools/game.py run tests/e2e/r6-e9-1-on.cmd tests/e2e/r6-e9-2-names.cmd`: game.py gives
# every DLL its name back at the end. They need the game in French and the players' mods of 2027-01-01.
# expect-log: OverTheHillUnlimited.MelonLoader.dll turned on for the next start
# expect-log: OTHPerfFix.dll turned on for the next start
# expect-log: QuickShift.dll turned on for the next start
# expect-log: OTH.WetWorld.dll turned on for the next start
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait seconds 0.2
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text Over the Hill Unlimited
key Enter
wait seconds 0.3
key Enter
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
key Escape
wait seconds 0.3
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text Performance Fixes
key Enter
wait seconds 0.3
key Enter
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
key Escape
wait seconds 0.3
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text QuickShift
key Enter
wait seconds 0.3
key Enter
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
key Escape
wait seconds 0.3
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait until 2 ui.OTH.ModSettings/Content/Mod.Name.text Wet World
key Enter
wait seconds 0.3
key Enter
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
