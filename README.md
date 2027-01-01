# oth-mods

BepInEx 6 (IL2CPP) mods for Over the Hill, kept working across game updates. Mods whose authors no longer update them are reworked here under a name of their own, from a spec of what they do; each rework's section credits the original mod it comes from.

This is not a modpack: a release holds the mods built here and an install note that links the other mods we play with, on their authors' pages. The reworks to come are in `docs/ROADMAP.md`.

Every mod needs BepInEx 6 IL2CPP (be.794) in the game folder. Install one by copying its DLL to `BepInEx/plugins/`; `BepInEx/LogOutput.log` shows its load line. The whole install, BepInEx and the other mods we play with included, is in [`docs/INSTALL.md`](docs/INSTALL.md).

## OTH.PebbleMultiplier

Multiplies every pebble gain by a whole number: x2, x3, x5... Meteorites, point of interest rewards and refunds are all multiplied.

1. Copy `OTH.PebbleMultiplier.dll` to `BepInEx/plugins/`.
2. Launch the game once: it writes `BepInEx/config/oth.pebblemultiplier.cfg`.
3. Set `Multiplier` in that file (2 by default, 1 leaves the gains unchanged) and save it: the change applies at once, even while the game runs.

With OTH.ModSettings installed, the multiplier is also in its panel (F9); the change applies at once. It is no longer on OTH Mod Manager's MODS page, whose ON/OFF switch no longer applies to it.

To test it, play a gain (a meteorite, a point of interest crate) and compare the balance on screen with the log. `BepInEx/LogOutput.log` shows `Pebble Multiplier 0.2.0 loaded: pebble gains x2`, then one line per multiplied gain: `Pebbles +15 x2 = +30`, and `Multiplier changed: x2 -> x3` when the file is saved with a new value or the panel changes it.

## OTH.ModSettings

One panel in the game for the settings of every mod: F9, or the "Mods" button of the pause menu and of the game's settings menu. It opens over the main menu, the garage and the drive, where the car's controls are off while it is open; the game is not paused. The mods are on the left, the settings of the chosen one on the right, with the description the mod gives. Everything but typing works with a pad.

It is a rework of [ModConfigurator](https://www.nexusmods.com/overthehill/mods/62) by Probastian, whose Settings tab fails since the 2026-12-17 game update, written here from a description of its behavior and none of its code (`docs/specs/ModConfigurator.md`). Setting the mods from inside the game is Probastian's idea; thanks to them. Remove or disable ModConfigurator before installing it.

- It sets the BepInEx mods and, when [MelonBridge](https://github.com/JordanOlivet/MelonBridge) runs them, the MelonLoader ones. A change applies at once when the mod follows its settings while it runs; some read theirs only at the game's start.
- A number with known bounds gets a bar, another one arrows, and any value can be typed at the keyboard. Each setting can go back to its default, or to its value from before the panel opened.
- Four lines above the mods gather settings of every mod. "Search" finds them by a part of their name, their section's or their mod's, whatever the accents and the capitals. "Favorites" holds the ones you marked, which bear a star. "Modified" holds those that differ from their default; one put back to its default stays there until you leave the view. "Keys" holds every mod's keys, changes them, and warns when the game or another mod uses the same one.
- "Mod enabled" turns a mod off or on at the next start, by renaming its DLL `*_disabled` or back. It warns when another mod needs the one turned off, and offers to turn on what a mod needs.
- It is in French when the game is, else in English; the other authors' descriptions stay as they wrote them.

| Action | Keyboard | Pad |
|--------|----------|-----|
| Move, change a value | arrows | d-pad or left stick |
| Enter a mod's settings, toggle, type a value | Enter | A |
| Back, then close | Escape | B |
| Previous or next mod, from the settings | Page Up, Page Down | LB, RB |
| Reset to the default (in the list: the whole mod but its keys, after a confirmation) | Delete | X |
| Put back the value from before | Backspace | Y |
| Mark a favorite, or take the mark off | Insert | press the left stick |
| Search | F3 | typing needs the keyboard; A on "Search" goes to the last results |

The mouse works too. To install it, copy `OTH.ModSettings.dll` to `BepInEx/plugins/`. The opening key is one of its own settings, also in `BepInEx/config/oth.modsettings.cfg`, which holds the favorites too.

To test it, press F9 in the main menu. `BepInEx/LogOutput.log` shows `Mod Settings 0.3.0 loaded in game ...`, then `Panel opened over StateMainMenu`, and a `Settings read:` line with each mod and its number of settings. Played with a real pad and a real mouse while driving; not tested in multiplayer.

A mod of your own can describe its settings to the panel, without a reference to it: copy `build/ModSettingTag.cs` and attach one to each BepInEx entry (`docs/adr/020-setting-tags.md`).

## OTH.GarageStatistics

A performance card in the mechanic menu: the car's class (D to S) and performance index, five bars on one scale shared by every car (Top Speed, Acceleration, Climbing, Handling, Off-road), its power, torque, weight, drivetrain, gears and tires, and on a second tab its driving data: the car's side view with its center of gravity, the tip-over angles, the ground clearance, the top speed of each gear, the turning radius and the winch. A highlighted part shows each value before and after its purchase, the car selection screen shows the highlighted car, any car of that list can be pinned to compare the others with it in blue, each with the parts it carries when you own it, and a marker can show the center of gravity on the car itself. The values are computed from the game's physics data; the mod changes nothing in the game, the save or the network. The card is in French in a French game, in English otherwise.

It is a rework of [OTHCarStats](https://www.nexusmods.com/overthehill/mods/95) by KoZi (MIT), broken since the 2026-12-17 game update, written here from a description of its behavior and none of its code (`docs/specs/OTHCarStats.md`). The card and its computations come from KoZi's design; thanks to them. Remove or disable OTHCarStats before installing it: both draw a card in the same place.

1. Copy `OTH.GarageStatistics.dll` to `BepInEx/plugins/`.
2. Open the mechanic menu: the card shows at the top right. The first opening of a session takes about a second, while the mod reads every car of the game.

| Control | Keyboard | Pad |
|---------|----------|-----|
| Performance or Driving tab | V | tap the right stick |
| Compare with the car highlighted in the car list; on that car, stop | C | tap View (Share on PlayStation) |
| On the other pages, stop comparing or compare again with the same car | C | tap View |
| Stop comparing, wherever you are | | hold View |
| Show or hide the center of gravity marker, on the car you drive | B | hold the right stick |

The footer of the card shows the hints of the device used last, with the game's button icons. The settings are in OTH.ModSettings' panel (F9) when it is installed, where a change applies at once, and in `BepInEx/config/oth.garagestatistics.cfg`, read at the next start: `Card.Enabled`, `Card.Units` (`Metric` or `Imperial`), the keys (`Keys`, names of Unity's `Key` enumeration) and the pad buttons (`Pad`, names of Unity's `Gamepad` controls, and `HoldSeconds`, 0.5 by default). The mod writes `Remembered.LastCompareCarId` and `Remembered.CogMarkerPinned` when the menu closes.

To test it, open the mechanic menu. `BepInEx/LogOutput.log` shows `Garage Statistics 0.3.1 loaded in game ...`, then at the first opening `Stats scale built from 21/21 car(s)` with the five ranges, and one `Card shows <car> ...: PI <n> <class>, bars ...` line each time the card changes. The mod reads the local player's car only, so in multiplayer each player sees their own; not tested in multiplayer yet.

## OTH.PerformanceTuning

Three settings that lower the graphics card's work, and so its power at the same frame rate, where the game's own options have no setting for it. They are in OTH.ModSettings' panel (F9), where a change applies at once, and in `BepInEx/config/oth.performancetuning.cfg`, read at the next start. Each one only lowers the game's value, and gives it back at the end of its range.

| Setting | Default | The game's own | What it does |
|---------|---------|----------------|--------------|
| `InternalResolution` | 0.94 | 1 | What the upscaler (DLSS, FSR) starts from, on each side, as a share of what its mode gives. No effect with upscaling off, in native mode, and in Performance and Ultra Performance. |
| `GrassDistance` | 70 | 200 | The distance in metres up to which grass keeps its full density. |
| `LodBias` | 1.5 | 2 at Ultra | How far trees and objects keep their detailed models. Its effect shows: distant trees turn into flat shapes. 2 keeps the game's look, for 3 to 5 W more and a few late frames in the heaviest places. No effect at High and below, where the game is under it already. |

It is a rework of [Performance Fixes](https://www.nexusmods.com/overthehill/mods/68) by Hansenbansen, written here from a description of its behavior and none of its code (`docs/specs/PerformanceFixes.md`). The idea of these settings and their values are Hansenbansen's; thanks to them. The original does more: only what the measures showed to matter is here. The game's own options for the volumetric fog and the ambient occlusion replace two others: set each one level lower. With them, on the game's flybys at 3840x2019 with DLSS Balanced and an RTX 4070 Ti SUPER, the card takes 238 and 217 W instead of 250 and 241, and holds 120 frames a second instead of 105 and 114 (2026-12-29). Remove or disable Performance Fixes before installing it: while both are loaded, this mod does nothing and says so in the log.

To test it, copy `OTH.PerformanceTuning.dll` to `BepInEx/plugins/` and enter a map. `BepInEx/LogOutput.log` shows `Performance Tuning 0.1.0 loaded in game ...`, then `Full grass distance: 200 -> 70 m, the game's is 200` and `Internal resolution: Balanced starts from 2123x1116, the game's is 2258x1187`, with the sizes of your screen and mode. A LOD bias without effect says so there, and so does the upscaler when it is turned off during play. It changes only what the local player sees; not tested in multiplayer.

## After a game update: what broke

```sh
dotnet run --project tools/MissingMembers -c Release -- "C:/Program Files (x86)/Steam/steamapps/common/over the hill"
```

Lists, for every DLL of `BepInEx/plugins` and `Mods` (not the `*_disabled` ones), the game types and members it uses that the installed game no longer has, where the mod uses them, and the methods of the same name the game has now. It reads the game from `BepInEx/interop`, which BepInEx regenerates at the first launch after an update: launch the game once first. The report header gives that folder's date. Patches that name their target in a `[HarmonyPatch]` attribute or with a constant string (`AccessTools.Method(typeof(X), "Name")`) are checked too; a reflection call whose target is built at run time is listed as "not checked". Exit code 1 when something is missing.

## Prepare a release

```sh
dotnet run --project tools/ReleaseManifest -c Release -- JordanOlivet/oth-mods v0.3.0 <folder> release
```

Writes `manifest.json` in the folder that holds the files to publish, every mod of the set and nothing else; publish it with them. It gives each mod's version, file, SHA-256 and size, and the BepInEx build they were tested on (`docs/adr/028-release-manifest.md`). A mod that did not change is published as the same file as in the release before. The tool downloads both BepInEx zips to check their address and SHA-256, which can take minutes. It also compares the set with the latest published release. Exit code 1 and no file when something is wrong: a mod left out, a DLL built again under a version already published, a plugin version that is not the DLL's file version.

Another repository's release takes its own name and tag, and `none` for the BepInEx build: `JordanOlivet/MelonBridge v0.1.0 <folder> none`.

## Build

```sh
dotnet build oth-mods.slnx -c Release
```

Each mod is `src/<Mod>/bin/Release/net6.0/<Mod>.dll`. OTH.GarageStatistics, OTH.ModSettings and OTH.CoDriver compile their game layer against the interop assemblies of the installed game, which BepInEx writes to `BepInEx/interop` at the first launch; the game folder is the Steam one unless `-p:OthGameFolder=<folder>` or `OTH_GAME_FOLDER` names another. Without it, as in CI, their game layer is left out and only their core is built and tested. Nothing from the game enters the repository.

`OTH.CoDriver` is the test mod: it drives the game from command files (`tests/e2e/`, `tools/codriver.py`, `tools/game.py`). It is for development only and no release ships it.

## License

MIT, see `LICENSE`.
