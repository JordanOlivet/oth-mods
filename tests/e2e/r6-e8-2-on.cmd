# R-6 E.8, second start: see r6-e8-1-off.cmd. "off" in the log's list is a mod its loader did not load.
# expect-log: QuickShift.dll: QuickShift \S+ by .* loaded
# expect-log: Settings read: .*QuickShift \d+, .*Elevation off, .*Pebble Multiplier off
# expect-log: Elevation.dll turned on for the next start
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings.active true
wait seconds 0.3
# Baja Bug is three lines below the last one shown, Elevation the next.
mouse 0.5 OTH.ModSettings/Content/Mods/Mod18
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
key DownArrow
wait seconds 0.15
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Baja Bug
key DownArrow
wait until 3 ui.OTH.ModSettings/Content/Mod.Name.text Elevation
ui OTH.ModSettings/Content/Mod.Origin
key Enter
wait seconds 0.3
key RightArrow
wait until 3 ui.OTH.ModSettings/Content/Settings/Row0/Value.text Oui
screenshot r6-e8-second-start
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
