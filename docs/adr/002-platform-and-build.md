# ADR-002 — C# on net6.0, BepInEx 6 be.788 from NuGet, game types found by name, no game file in the repository

**Date**: 2026-12-19 · **Status**: accepted

The same platform as OTH.PebbleMultiplier (its ADR-001), proven there in the game.

## Decision

- Mods are C#, targeting `net6.0`: BepInEx 6 IL2CPP hosts its own CoreCLR 6 in Over the Hill, so a plugin cannot use a later runtime. `CheckEolTargetFramework` is off because net6.0 is out of support, and that warning would fail the build (ADR-003).
- They build against `BepInEx.Unity.IL2CPP` 6.0.0-be.788, the build installed in Over the Hill, from the BepInEx NuGet feed, compile-time only. Its dependency on a Cpp2IL development build needs the Samboy feed; both feeds are in `nuget.config`.
- A mod reaches the game's types by name at run time, through `Type.GetType("<name>, Assembly-CSharp")` and Harmony's `AccessTools`, instead of compiling against the game's interop assemblies. A name that a game update removed throws at load, and BepInEx logs it.
- Nothing from the game enters the repository: no game assembly, no interop assembly, no decompiled code. `.gitignore` refuses every `*.dll`. The build runs in CI without the game.
- The SDK is .NET 11, pinned to its band in `global.json`; the solution is `oth-mods.slnx`, the XML format, which the white space check can read.

## Rejected alternatives

- Referencing `BepInEx\interop\Assembly-CSharp.dll` from the game folder: type-checked calls, but the build would need the game installed and CI could not run it. A mod that touches many game members may reopen this decision with a new ADR.
- A later BepInEx build from the feed: the mods would be compiled against an API newer than the one they run on.
