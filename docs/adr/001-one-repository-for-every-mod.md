# ADR-001 — One repository for every maintained mod, each a native BepInEx plugin, shipped as one pack

**Date**: 2026-12-19 · **Status**: accepted

The user and a friend play Over the Hill together and must run the same mods. Game updates broke several third-party mods whose authors no longer update them.

## Decision

- Every mod the user maintains lives in this repository, one project per mod under `src/`, in one solution. OTH.PebbleMultiplier, started in its own repository, moves here (R-2).
- Each mod is a native BepInEx 6 IL2CPP plugin, not a MelonLoader mod: it does not depend on MelonBridge, one layer less that a game update can break.
- The mods ship together as one pack with one version, so both players install the same set.
- The tools that find what a game update broke live here too, so one run checks every mod after an update.

## Rejected alternatives

- One repository per mod, as PebbleMultiplier started: each mod versions alone, but a game update means a check and a release in each repository, and the pack has to be assembled by hand.
- MelonLoader mods loaded through MelonBridge: closer to the mods they replace, but MelonBridge would have to be maintained in the chain as well.
