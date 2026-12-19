# ADR-008 — Find what a game update broke with a C# tool reading the mods' metadata with Mono.Cecil

**Date**: 2026-12-19 · **Status**: accepted

After a game update, a mod fails when a game type or member it uses is gone or changed its signature. The game's log shows it only for the code that runs, one launch at a time, and MelonBridge only for the MelonLoader mods it loads. ADR-001 puts the tools that find these breaks in this repository; R-5 to R-8 start from their list.

## Decision

- `tools/MissingMembers` is a C# console tool (`net10.0`, in `oth-mods.slnx`), reading assemblies with Mono.Cecil. Run: `dotnet run --project tools/MissingMembers -c Release -- "<game folder>"`.
- The game is BepInEx's interop (`BepInEx/interop/*.dll`), for the mods of `BepInEx/plugins` and the MelonLoader mods of `Mods` alike: MelonBridge runs both on BepInEx's interop, and MelonLoader's own `MelonLoader/Il2CppAssemblies` is not regenerated when only BepInEx runs. A MelonLoader mod's `Il2Cpp` prefix (on assemblies, and on namespaces, the global one becoming `Il2Cpp`) is removed when the name as written is not the game's.
- Checked: the type and member references in the mod's metadata, as the runtime binds them: a type in its assembly, a method with its parameter and return types, a field with its type, a constructor on its own type only; the targets of `[HarmonyPatch]` attributes; the `typeof` and constant strings passed to `AccessTools` (methods, constructors, fields, properties, `TypeByName`), to `Type.GetType` and to `System.Type`'s lookups (`typeof(X).GetMethod("Name")`). A method named by a string is checked by name, any overload.
- A reflection call whose type or name is not a constant is listed as "not checked", with where it is: the tool says what it could not see instead of hiding it. Two exceptions keep the list readable: a `System.Type` lookup on a type that is not a constant (libraries do it all the time), and an `AccessTools` call where neither argument is one (a helper passing its own arguments on). `AccessTools.TypeByName` of a name in the global namespace the game does not have is listed, not reported: it may be another mod's type.
- Files ending in `_disabled` are not scanned.
- The report goes to the console; the exit code is 1 when something is missing, 2 when the folder cannot be checked (no interop, or an interop file that is not an assembly). A mod file that cannot be read is reported as skipped, and the others are still checked.
- Tests compile their fixture assemblies from source with Roslyn: no game or mod file enters the repository (ADR-004).

## Rejected alternatives

- A Python tool under `tools/`: Python has no maintained reader of .NET metadata and IL as complete as Cecil.
- `System.Reflection.Metadata` instead of Cecil: no dependency, but reading method bodies needs an opcode decoder written here.
- Checking MelonLoader mods against `MelonLoader/Il2CppAssemblies`: those are stale after an update (dated 2026-12-03 when BepInEx's were 2026-12-17).
- Metadata references only: it misses the patches that name their target by string, such as Performance Fixes' remote headlight shadows.
- Resolving the names the mods of this repository build at run time (`GameType(name)` in OTH.PebbleMultiplier): it needs data flow across methods; listing the call as not checked is enough while those mods log their own failure at load.
