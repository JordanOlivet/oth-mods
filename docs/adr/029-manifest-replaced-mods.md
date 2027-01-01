# ADR-029 — The manifest says which mods each of ours replaces

**Date**: 2027-01-01 · **Status**: accepted · **Amends**: ADR-028 (a field added to the format)

A rework and the mod it comes from must not run together: OTH.GarageStatistics and OTHCarStats draw a card in the same place, and OTH.PerformanceTuning does nothing while Performance Fixes is loaded. `docs/INSTALL.md` has the player turn the old one off by hand. The launcher installs the rework, so it has to know.

## Decision

- A mod's entry can have a `replaces` list, each with the `name` and the `path` of the mod it takes the place of, from the game folder: `"replaces": [{ "name": "OTHCarStats", "path": "Mods/OTHCarStats.dll" }]`. The schema stays 1: a field is added without changing it (ADR-028).
- The launcher offers the player to turn that mod off, by renaming its DLL `<name>_disabled`, as OTH.ModSettings does. It never deletes it, nor does it without the player's agreement.
- `release/replaced-mods.json` holds the list, by the id of our mod, beside `release/bepinex.json`. `tools/ReleaseManifest` takes the `release` folder instead of the BepInEx file, and refuses an id the release does not carry, or a path that is not a DLL of `Mods/` or `BepInEx/plugins/`.

## Rejected alternatives

- The list in the launcher: the next rework would need a new launcher before its release could be installed properly.
- A `BepInIncompatibility` attribute on our plugins: BepInEx knows its own plugins only, and the mods replaced are MelonLoader ones.
