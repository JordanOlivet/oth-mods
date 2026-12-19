# R-7 E.3: the test mod's base. Start it in the game's main menu, then open the mechanic menu within 5 minutes.
state
ui OTH.NoSuchObject
screenshot e3-main-menu
wait until 300 merchant.open true
wait seconds 1
screenshot e3-merchant
