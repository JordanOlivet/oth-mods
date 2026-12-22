# ADR-021 — A file of ours, embedded in the menu, completes what the other mods declare

**Date**: 2026-12-22 · **Status**: accepted

The players' MelonLoader mods declare no bound, no choice and no key kind: these are in their descriptions, for a human. MelonBridge does not say which mod owns a category, and BepInEx knows no author.

## Decision

- `src/OTH.ModSettings/Core/mods.json`, embedded in the DLL, completes the mods we play with: per mod its author and its categories, per setting its name, French name, kind, where its key works, bounds, step, choices, and whether it is hidden, advanced, or needs a restart.
- It never holds a description of a third-party mod, translated or not: their pages ask before reuse. The menu shows the description the mod gives at run time.
- When the mod declares something itself, the mod wins.
- A category no mod claims is an entry of its own in the list.
- Its form is checked by the unit tests; an entry that matches no setting of a loaded mod logs one line, so a renamed setting is seen.

## Rejected alternatives

- A file next to the DLL: it can be edited by the player, but goes missing or stays old at an update.
- Reading the bounds out of the descriptions at run time: a wording change would silently change a bound.
