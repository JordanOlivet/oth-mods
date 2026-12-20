# oth-mods

BepInEx 6 (IL2CPP) mods for Over the Hill, kept working across game updates. Mods whose authors no longer update them are reworked here under a name of their own, from a spec of what they do; each rework's section credits the original mod it comes from.

This is not a modpack: a release holds the mods built here and an install note that links the other mods we play with, on their authors' pages. The reworks to come are in `docs/ROADMAP.md`.

Every mod needs BepInEx 6 IL2CPP (be.788) in the game folder. Install one by copying its DLL to `BepInEx/plugins/`; `BepInEx/LogOutput.log` shows its load line. The whole install, BepInEx and the other mods we play with included, is in [`docs/INSTALL.md`](docs/INSTALL.md).

## OTH.PebbleMultiplier

Multiplies every pebble gain by a whole number: x2, x3, x5... Meteorites, point of interest rewards and refunds are all multiplied.

1. Copy `OTH.PebbleMultiplier.dll` to `BepInEx/plugins/`.
2. Launch the game once: it writes `BepInEx/config/oth.pebblemultiplier.cfg`.
3. Set `Multiplier` in that file (2 by default, 1 leaves the gains unchanged) and save it: the change applies at once, even while the game runs.

With OTH Mod Manager installed, the multiplier is also on its MODS page (F7): select Pebble Multiplier and set Multiplier from x1 to x10 with the arrows; the change applies at once. A larger value can still be set in the file. The page's Mod ON/OFF switch applies after a restart.

To test it, play a gain (a meteorite, a point of interest crate) and compare the balance on screen with the log. `BepInEx/LogOutput.log` shows `OTH.PebbleMultiplier 0.1.0 loaded: pebble gains x2`, then one line per multiplied gain: `Pebbles +15 x2 = +30`, and `Multiplier changed: x2 -> x3` when the file is saved with a new value or the row on the MODS page changes it. With OTH Mod Manager, `Multiplier offered on OTH Mod Manager's MODS page` comes just before the load line, or `switched off on OTH Mod Manager's MODS page` when the mod is off there.

## OTH.GarageStatistics

A performance card in the mechanic menu: the car's class (D to S) and performance index, five bars on one scale shared by every car (Top Speed, Acceleration, Climbing, Handling, Off-road), its power, torque, weight, drivetrain, gears and tires, and on a second tab its driving data: a side view with the center of gravity, the tip-over angles, the ground clearance, the top speed of each gear, the turning radius and the winch. A highlighted part previews the car after its purchase, the car selection screen shows the highlighted car, any stock car can be compared in blue, and a marker can show the center of gravity on the car itself. The values are computed from the game's physics data; the mod changes nothing in the game, the save or the network.

It is a rework of [OTHCarStats](https://www.nexusmods.com/overthehill/mods/95) by KoZi (MIT), broken since the 2026-12-17 game update, written here from a description of its behavior and none of its code (`docs/specs/OTHCarStats.md`). The card, its texts and its controls are KoZi's design; thanks to them. Remove or disable OTHCarStats before installing it: both draw a card in the same place.

1. Copy `OTH.GarageStatistics.dll` to `BepInEx/plugins/`.
2. Open the mechanic menu: the card shows at the top right. The first opening of a session takes about a second, while the mod reads every car of the game.

| Control | Keyboard | Pad |
|---------|----------|-----|
| Performance or Driving tab | 1, 2 | tap the right stick |
| Compare with the next or previous stock car | . and , | tap View (Share on PlayStation) |
| Comparison on or off | C | hold View: off |
| Show the center of gravity marker on both tabs | B | hold the right stick |

The footer of the card shows the hints of the device used last, with the game's button icons. Settings, in `BepInEx/config/oth.garagestatistics.cfg`, read at the next start: `Card.Enabled`, `Card.Units` (`Metric` or `Imperial`), `Card.CompareStockVsStock`, the keys (`Keys`, names of Unity's `Key` enumeration) and the pad buttons (`Pad`, names of Unity's `Gamepad` controls, and `HoldSeconds`, 0.5 by default). The mod writes `Remembered.LastCompareCarId` and `Remembered.CogMarkerPinned` when the menu closes.

To test it, open the mechanic menu. `BepInEx/LogOutput.log` shows `OTH.GarageStatistics 0.1.0 loaded in game ...`, then at the first opening `Stats scale built from 21/21 car(s)` with the five ranges, and one `Card shows <car> ...: PI <n> <class>, bars ...` line each time the card changes. The mod reads the local player's car only, so in multiplayer each player sees their own; not tested in multiplayer yet.

## After a game update: what broke

```sh
dotnet run --project tools/MissingMembers -c Release -- "C:/Program Files (x86)/Steam/steamapps/common/over the hill"
```

Lists, for every DLL of `BepInEx/plugins` and `Mods` (not the `*_disabled` ones), the game types and members it uses that the installed game no longer has, where the mod uses them, and the methods of the same name the game has now. It reads the game from `BepInEx/interop`, which BepInEx regenerates at the first launch after an update: launch the game once first. The report header gives that folder's date. Patches that name their target in a `[HarmonyPatch]` attribute or with a constant string (`AccessTools.Method(typeof(X), "Name")`) are checked too; a reflection call whose target is built at run time is listed as "not checked". Exit code 1 when something is missing.

## Build

```sh
dotnet build oth-mods.slnx -c Release
```

Each mod is `src/<Mod>/bin/Release/net6.0/<Mod>.dll`. OTH.GarageStatistics and OTH.CoDriver compile their game layer against the interop assemblies of the installed game, which BepInEx writes to `BepInEx/interop` at the first launch; the game folder is the Steam one unless `-p:OthGameFolder=<folder>` or `OTH_GAME_FOLDER` names another. Without it, as in CI, their game layer is left out and only their core is built and tested. Nothing from the game enters the repository.

`OTH.CoDriver` is the test mod: it drives the game from command files (`tests/e2e/`, `tools/codriver.py`, `tools/game.py`). It is for development only and no release ships it.

## License

MIT, see `LICENSE`.
