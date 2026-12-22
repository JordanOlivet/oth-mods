# R-6 E.8, third start: see r6-e8-1-off.cmd. Elevation runs again, OTH.PebbleMultiplier is still off.
# expect-log: Elevation.dll: Elevation \S+ by .* loaded
# expect-log: Settings read: .*Elevation \d+, .*OTH.PebbleMultiplier off
wait until 120 topState StateMainMenu
wait seconds 2
key F9
wait until 5 ui.OTH.ModSettings.active true
key F9
wait until 3 ui.OTH.ModSettings.active false
wait seconds 0.5
