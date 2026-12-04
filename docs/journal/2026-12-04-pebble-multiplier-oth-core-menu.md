# 2026-12-04 — Set the multiplier from the OTH Mod Manager menu (R-7)

## Plan

- Goal: the "Multiplier" setting shows in OTH Mod Manager's MODS menu (F7), with the game's own widgets, and a change applies at once. Without OTH Mod Manager the plugin works as before.
- Approach: register with OTH Mod Manager's public API (`OverTheHillPlus.Api.Mods.Register`) from the plugin's `Load`, with a `DrawSimple` that draws one `Page.Row.Choice` row (x1 to x10, "Custom" for a value outside) writing into the configuration entry. The plugin compiles against a stub assembly of our own that declares only the members it calls, never shipped, so CI builds without OTH Mod Manager. A soft `BepInDependency` on `com.oth.core` orders the loads; the plugin calls the bridge only when OTH Mod Manager is loaded, and catches and logs a failure of the API. The plugin honors the menu's ON/OFF switch (`Mods.IsEnabled`): off, it patches nothing at the next start.
- Decided with the user: the plugin does not call `Advantage.MarkUsed`, so Steam achievements unlock as usual.
- Test level: unit for the value to menu position mapping in `PebbleMath`; end-to-end by hand in the game, with and without OTH Mod Manager; the integration level stays absent.
- Risks: a later OTH Mod Manager version that changes its API (caught: the menu goes, the multiplier stays); the stub drifting from the real assembly, which only a run in the game shows.

## Found

- OTH Mod Manager 1.5.3 (`com.oth.core`, `BepInEx/plugins/Salochi/OTH.Core.dll`), decompiled with ilspycmd into the session's scratchpad, never into the repository. A plugin it does not know shows as an "Other creator" card with an ON/OFF switch and no settings.
- `Mods.Register` finds the calling DLL with `Assembly.GetCallingAssembly()` and uses its path to drop that DLL's "Other creator" card. Called through reflection it would see `System.Private.CoreLib`, and the mod would show twice: hence a compiled call through a stub.
- `Mods.ConfigFor(id)` opens `oth.<id>.cfg`, which for `pebblemultiplier` is the plugin's own file; the plugin never calls it, and OTH Mod Manager calls it only for its own `core`.
- `Page.Row.Choice` passes the new position to its callback; a position of -1 shows "Custom".
- BepInEx ConfigurationManager 19.1.0 (F1) opens an empty window in this game: `GUILayoutUtility.GetLastRect` fails with `NotSupportedException: Method unstripping failed` at `UnityEngine.GUILayoutGroup.GetLast()`, a method the game's build stripped and Il2CppInterop cannot restore.
- In the native MODS page, a click anywhere on a choice row is a "press", which OTH Mod Manager turns into the next value, wrapping after the last; only the small ◀ ▶ arrows (or the keyboard arrows) step back. Seen by the user, read in OTH.Core's `GameRow` and `Recorded.Choice`: OTH Mod Manager's behavior, not the plugin's.
- A slider was weighed instead: the public API's only bar, `Page.Row.Slider`, takes a `ConfigEntry<float>`, which would change the setting's type in the file. Kept the choice row once the arrows proved to work.

## Done

- `PebbleMath`: the x1 to x10 labels, a multiplier's menu position (-1 outside), the multiplier at a position.
- `stubs/OTH.Core`: `ModInfo` (the fields the plugin sets), `Mods.Register`, `Mods.IsEnabled`, `Page.Row.Choice`, with OTH.Core 1.5.3's signatures; referenced with `Private=false`, version 0.0.0.0. The built plugin references `OTH.Core, Version=0.0.0.0` and the output holds no `OTH.Core.dll`.
- `OthCoreMenu` and `Plugin`: a soft dependency on `com.oth.core`; registration from `Load` when the chainloader has it; the ON/OFF switch honored at start; a refused registration or an exception logs a warning naming the configuration file.
- ADR-005; README, `CLAUDE.md`, status.

## Verified

- Unit tests: 22 passed. `PlacesAMultiplierInTheMenu` was seen failing with `MenuPosition` returning `multiplier` (the cases 1, 2 and 10 failed); `OffersOneToTenInTheMenu` and `ReadsAMultiplierFromTheMenu` with `MultiplierAt` returning `position` (4 failures). The check passed at each commit.
- In the game, played by the user with the build of `74a07c4`: `LogOutput.log` shows `Multiplier offered on OTH Mod Manager's MODS page`, then `pebble gains x3`; the page shows Pebble Multiplier (CLIENT) with its Mod switch and a Multiplier row at X2 to X10; `Multiplier changed` lines from x3 up to x10, `x10 -> x1`, and back steps such as `x3 -> x2`.
