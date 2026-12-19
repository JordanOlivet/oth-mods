# ADR-012 — Compile a mod's game layer against the installed game's interop assemblies, and leave it out where they are absent

**Date**: 2026-12-19 · **Status**: accepted · **Amends**: ADR-002 (its "game types found by name" and its rejected reference to the interop)

ADR-002 finds the game's types by name at run time, which fits OTH.PebbleMultiplier and its three members. The OTHCarStats rework (R-7) touches about 45 game types and 170 of their members, and about 50 Unity types: its whole stats card is built from Unity's UI. ADR-002 said itself that such a mod may reopen the decision (journal 2026-12-19-r7-othcarstats, D.1).

## Decision

- A mod that touches many game members compiles against the interop assemblies of the installed game, `<game>/BepInEx/interop/`, which BepInEx generates at the game's first start after an update. The compiler is then the first missing members check: a member a game update removed or changed fails the build.
- The game folder is the MSBuild property `OthGameFolder`. Its default is the Steam path of `CLAUDE.md`; the environment variable `OTH_GAME_FOLDER` overrides it, and so does `-p:OthGameFolder=<folder>`.
- A mod lists the interop assemblies it uses, by name, as `GameInterop` items in its project; only those are referenced, never shipped (`Private=false`): the game loads its own.
- Such a mod has one project with two folders. `Core/` is pure: no game, Unity or BepInEx type, unit-tested. `Game/` holds everything that touches the game, Unity or BepInEx, the plugin class included.
- Where the interop folder is absent, as in CI, the build leaves `Game/` out and prints a line that names the folder it looked for. CI then still compiles `Core/`, which proves it uses no game type, and runs its tests. The check prints which case ran.
- Nothing from the game enters the repository. A mod's release DLL is built on the user's machine, against the game it ships for (ADR-009).
- A mod with few game members may keep ADR-002's lookup by name; OTH.PebbleMultiplier does.

## Rejected alternatives

- Hand-written stubs of each interop assembly, as ADR-007 does for OTH.Core: about a dozen stub projects and 1,500 to 2,000 lines mirroring the game's and Unity's declarations, growing with every rework. CI would compile everything, but against our own claims: a stale stub, or an enum value the game renumbered, compiles and fails only in the game.
- Reflection by name for every member, as ADR-002: no compile check on about 400 members, and a UI built through reflection.
- Committing the interop assemblies: they are generated from the game's code, which the repository never holds (ADR-002, ADR-010).
