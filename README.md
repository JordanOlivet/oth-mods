# oth-mods

BepInEx 6 (IL2CPP) mods for Over the Hill, kept working across game updates. Mods whose authors no longer update them are reworked here under a name of their own, from a spec of what they do; each rework's section credits the original mod it comes from.

This is not a modpack: a release holds the mods built here and an install note that links the other mods we play with, on their authors' pages. The reworks to come are in `docs/ROADMAP.md`.

Every mod needs BepInEx 6 IL2CPP (be.788) in the game folder. Install one by copying its DLL to `BepInEx/plugins/`; `BepInEx/LogOutput.log` shows its load line.

## OTH.PebbleMultiplier

Multiplies every pebble gain by a whole number: x2, x3, x5... Meteorites, point of interest rewards and refunds are all multiplied.

1. Copy `OTH.PebbleMultiplier.dll` to `BepInEx/plugins/`.
2. Launch the game once: it writes `BepInEx/config/oth.pebblemultiplier.cfg`.
3. Set `Multiplier` in that file (2 by default, 1 leaves the gains unchanged) and save it: the change applies at once, even while the game runs.

With OTH Mod Manager installed, the multiplier is also on its MODS page (F7): select Pebble Multiplier and set Multiplier from x1 to x10 with the arrows; the change applies at once. A larger value can still be set in the file. The page's Mod ON/OFF switch applies after a restart.

To test it, play a gain (a meteorite, a point of interest crate) and compare the balance on screen with the log. `BepInEx/LogOutput.log` shows `OTH.PebbleMultiplier 0.1.0 loaded: pebble gains x2`, then one line per multiplied gain: `Pebbles +15 x2 = +30`, and `Multiplier changed: x2 -> x3` when the file is saved with a new value or the row on the MODS page changes it. With OTH Mod Manager, `Multiplier offered on OTH Mod Manager's MODS page` follows the load, or `switched off on OTH Mod Manager's MODS page` when the mod is off there.

## After a game update: what broke

```sh
dotnet run --project tools/MissingMembers -c Release -- "C:/Program Files (x86)/Steam/steamapps/common/over the hill"
```

Lists, for every DLL of `BepInEx/plugins` and `Mods` (not the `*_disabled` ones), the game types and members it uses that the installed game no longer has, where the mod uses them, and the methods of the same name the game has now. It reads the game from `BepInEx/interop`, which BepInEx regenerates at the first launch after an update: launch the game once first. The report header gives that folder's date. Patches that name their target in a `[HarmonyPatch]` attribute or with a constant string (`AccessTools.Method(typeof(X), "Name")`) are checked too; a reflection call whose target is built at run time is listed as "not checked". Exit code 1 when something is missing.

## Build

```sh
dotnet build oth-mods.slnx -c Release
```

Each mod is `src/<Mod>/bin/Release/net6.0/<Mod>.dll`. The build needs no game file: the mods find the game's types by name at run time.

## License

MIT, see `LICENSE`.
