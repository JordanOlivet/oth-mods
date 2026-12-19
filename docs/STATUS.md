# Status

- The repository has its docs, its check (`uv run tools/check.py`) and its CI. It holds no mod yet.
- Broken in the installed game, seen in `BepInEx/LogOutput.log` on 2026-12-19: Wet World (`MicroSplatDisplacementUtilities.GetAnimalVerticalOffset` and `CameraTerrainOffset.get_snowDisplacementScale` are gone), OTHCarStats (`InventoryUtility.GetAllMountedParts` is gone), ModConfigurator (`ContextUISettingsMenu.get_InterfaceButton` is gone), Performance Fixes (its remote headlight shadows patch does not install). Salochi Core runs with a local Cecil patch (issue Salochi/oth-cars#1).
- Loaded without an error on 2026-12-19: Better Shadows, Dynamic Weather, Fast Travel, Elevation, Improved Engine Sounds, Upgrade Refund, OTH.PebbleMultiplier. Not tested in play since the update.
