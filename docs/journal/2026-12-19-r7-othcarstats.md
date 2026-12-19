# 2026-12-19 — R-7 OTHCarStats rework, with the test mod's base

The first clean-room rework (ADR-010) and the test mod's base (ADR-011). OTHCarStats 1.0.1 (KoZi, Nexus page 95) is broken since the 2026-12-17 game update: its stats card fails at each opening of the mechanic menu, on `InventoryUtility.GetAllMountedParts(CarInfo)`, gone.

## Spec

- A reading agent decompiled `Mods/OTHCarStats.dll` in the scratchpad, read its README, changelog and license, ran the missing members tool, and wrote `docs/specs/OTHCarStats.md` (475 lines, 17 features F1 to F17). It deleted the decompiled folder (sources, interop decompiled, ilspycmd) and its absence was checked. Its report to the orchestrating session held no code.
- The orchestrating session read the spec only, never the decompiled files nor the reading agent's transcript, and scanned the spec for code-like text (`=>`, statement ends, braces, `if (`, code fences): none.
- The reading agent's leads: `InventoryUtility.GetMountedPlacements(CarInfo)` and `VehicleCustomizationController.GetMountedPlacements()` likely replace the two gone members (confidence high on the replacement, medium on the exact contents). The original patches no per-frame game method: Harmony postfixes on `StateMerchantMenu` only; its own `Update` runs each frame but does almost nothing outside the menu.

## Decided with the user

- The user read the spec's outline and signs it off.
- The unknowns (spec section 11) are settled by assumption: the rework chooses what makes it work as the players want, when it meets one, and the journal records each choice.
- The first release holds every feature except F12 (state kept across visits: pinned marker, last compared car) and F13 (CSV export and diagnostic lines behind `EnableDataDump`). F13 only if the rework needs it to test or debug; otherwise the test mod reads what a test needs.

## Next

- The implementation is written by a session that never saw the original's code (ADR-010): this session read only the spec, but hands over to a new one, as `CLAUDE.md` asks.
- Plan before code (it crosses modules and sets the test mod's file protocol): the rework's name, its project layout and pure core, the test mod's name, folder, base commands (`state`, a capture) and what it reads of the stats card, the test levels, the risks. The plan is this file's next section, validated by the user before any code.
