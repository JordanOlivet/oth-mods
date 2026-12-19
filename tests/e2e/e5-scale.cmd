# R-7 E.5: the stats scale. Start it in the game's main menu, then open the mechanic menu within 5 minutes.
# The evidence is in BepInEx/LogOutput.log: OTH.GarageStatistics' "Stats scale built" line next to OTHCarStats' own.
state
wait until 300 merchant.open true
wait seconds 3
state
