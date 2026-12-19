# Status

- The repository has its docs, its check (`uv run tools/check.py`) and its CI.
- OTH.PebbleMultiplier lives here with its history (R-2); its old repository is archived. It multiplies pebbles at `PlayerInventory.AddItem` when the item is the money item and no profile is passed (ADR-005). Multiplier in `BepInEx/config/oth.pebblemultiplier.cfg`, 2 by default, applied as soon as the file is saved (ADR-006), and on OTH Mod Manager's MODS page (F7) when it is installed (ADR-007). Verified in the game on 2026-12-04: meteorites, live changes, the MODS page row; tested in multiplayer by the user. Not tested: refunds (R-11), car milestones (R-12), a save migration (R-13), the game without OTH Mod Manager, its ON/OFF switch.
- Broken in the installed game, seen in `BepInEx/LogOutput.log` on 2026-12-19: Wet World (`MicroSplatDisplacementUtilities.GetAnimalVerticalOffset` and `CameraTerrainOffset.get_snowDisplacementScale` are gone), OTHCarStats (`InventoryUtility.GetAllMountedParts` is gone), ModConfigurator (`ContextUISettingsMenu.get_InterfaceButton` is gone), Performance Fixes (its remote headlight shadows patch does not install). Salochi Core runs with a local Cecil patch (issue Salochi/oth-cars#1), yet still uses 11 game members that changed (journal 2026-12-19-missing-members-tool). The unidentified Harmony warning, `LightsController.Start` not found, is Performance Fixes'.
- Loaded without an error on 2026-12-19: Better Shadows, Dynamic Weather, Fast Travel, Elevation, Improved Engine Sounds, Upgrade Refund, OTH.PebbleMultiplier. Not tested in play since the update.
- After a game update, `dotnet run --project tools/MissingMembers -c Release -- "<game folder>"` lists what each installed mod uses that the game no longer has (R-3, ADR-008); launch the game once first, so BepInEx regenerates its interop.
- Direction settled with the user on 2026-12-19 (journal 2026-12-19-direction): a public workspace to rework unmaintained mods as native BepInEx plugins, from a clean-room spec, tested with a test mod of our own, released on GitHub one rework at a time; no pack. The docs say so since R-15: ADR-009 (a release per rework), ADR-010 (the clean room, superseding ADR-004), ADR-011 (the test mod), the roadmap's sections per release.
- The installed mods, their source, author, license and state, and which are reworked: `docs/inventory.md` (R-4).

## Next

- R-7: the OTHCarStats rework with the test mod's base, its spec written first by a reading agent (ADR-010).
