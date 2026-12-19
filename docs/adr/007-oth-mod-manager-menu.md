# ADR-007 — Offer the multiplier in OTH Mod Manager's menu, compiled against a stub of its API

**Date**: 2026-12-04 · **Status**: accepted · **Amends**: ADR-006 (its rejected in-game menu), ADR-002 (one more compile-time stand-in; written as an amendment of the old repository's ADR-001, which ADR-002 carries on)

## Decision

- When OTH Mod Manager (`com.oth.core`, `OTH.Core.dll`) is loaded, the plugin registers with its public API from `Load` (`OverTheHillPlus.Api.Mods.Register`) as the mod `pebblemultiplier`, with one settings row: a `Page.Row.Choice` of x1 to x10 that writes the configuration entry. The entry's `SettingChanged` applies the value at once (ADR-006); a value outside the list, written in the file, shows "Custom".
- The dependency is optional: a soft `BepInDependency` on `com.oth.core` orders the loads, and the plugin calls the bridge only when the chainloader has it. Without OTH Mod Manager the plugin works from its file alone.
- The plugin honors the menu's ON/OFF switch: when `Mods.IsEnabled` says off, it patches nothing; the switch applies at the next start.
- The plugin compiles against `stubs/OTH.Core`, an assembly of our own named `OTH.Core` that declares only the members it calls, with their exact signatures and empty bodies. It is referenced with `Private=false`, so it is never shipped, and its version is 0.0.0.0, so the runtime binds to whichever OTH.Core is installed. CI builds without OTH Mod Manager.
- The calls to OTH.Core sit in one class, `OthCoreMenu`, in methods that are never inlined, so the plugin runs without OTH.Core. An exception of the API (a later version that changed it) is caught and logged as a warning; the multiplier stays set by the file. The row is drawn by OTH Mod Manager long after the registration: a failure there is logged once, then rethrown for OTH Mod Manager, which shows a mod's draw failure on its page.
- The plugin does not call `Advantage.MarkUsed`, which would hold Steam achievements: the user's choice.

## Rejected alternatives

- BepInEx ConfigurationManager (F1): in this game its window stays empty, because `GUILayoutGroup.GetLast` was stripped from the game's build and Il2CppInterop fails to restore it (`Method unstripping failed`).
- Calling OTH.Core's API through reflection: `Mods.Register` identifies the calling DLL with `Assembly.GetCallingAssembly()`, which a reflection call turns into `System.Private.CoreLib`; OTH Mod Manager would then show the plugin twice, as a registered mod and as an "Other creator".
- Referencing the real `OTH.Core.dll`: it cannot be committed (`.gitignore` refuses every DLL), so CI could not build.
- An in-game menu of our own: a window, its input and its styling for one number.
