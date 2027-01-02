# Install

How to install the mods of a release on Over the Hill (Steam), and the other mods we play with. Each release links this note at its tag, so it describes the set that was tested together.

## With the launcher

The [OTH Launcher](https://github.com/JordanOlivet/oth-launcher/releases/latest) does sections 1 and 2 by itself, on Windows and on the Steam Deck: it finds the game, installs BepInEx and the mods you tick, turns off the mods they replace unless you untick that line, and shows the updates later. Download the file ending in `windows-setup.exe` or `linux.AppImage`, start it with the game closed, and press "Install / update". On the Steam Deck, it also gives the launch option Steam needs. Of section 3, it only installs MelonBridge, on the Windows version of the game and if you tick it, not the other authors' mods.

On the game's native Linux version, the Steam Deck's by default, BepInEx as released sometimes crashes the game while it starts ([journal](journal/2027-01-02-r34-native-start-crash.md)). The launcher 0.1.2 or newer corrects it, in an install you already have too: press "Install / update" once. Windows is not concerned.

Windows can warn about the installer, which is not signed by a known publisher: "More info", then "Run anyway".

The rest of this note is the same install by hand, on Windows.

## 1. BepInEx

Every mod here is a BepInEx 6 plugin for the game's IL2CPP build.

1. Download BepInEx 6.0.0-be.794, Unity IL2CPP, Windows x64 (`BepInEx-Unity.IL2CPP-win-x64-6.0.0-be.794+54792c7.zip`) from the [bleeding edge builds](https://builds.bepinex.dev/projects/bepinex_be). Another build may work; this one is the one tested.
2. Extract it into the game folder, next to `over the hill.exe` (Steam: right click the game, Manage, Browse local files).
3. Launch the game once and wait for the main menu: the first launch takes up to a few minutes while BepInEx generates `BepInEx/interop`. Then quit.

You already have an older BepInEx 6, such as the be.788 of our releases up to v0.2.1? Quit the game and do the same three steps: extract the zip over the game folder and accept to replace the files. Your mods and their settings are kept. The mods of this release are tested on be.794 only.

The game opens with a black BepInEx console beside it. If the loading stops at its first lines, a click in that window has started a text selection, which holds the game: press Escape in it.

## 2. The mods of this release

1. Remove the mods these replace, or rename their DLL with `_disabled` at the end (`OTHCarStats.dll_disabled`):
   - `Mods/OTHCarStats.dll`: OTH.GarageStatistics reworks it, and both draw a card in the same place.
   - `Mods/ModConfigurator.dll`: OTH.ModSettings reworks it, and its own Settings tab fails since the game's update of 2026-12-17.
   - `Mods/OTHPerfFix.dll` (Performance Fixes): OTH.PerformanceTuning reworks it, and does nothing while both are loaded.
2. Copy `OTH.GarageStatistics.dll`, `OTH.ModSettings.dll`, `OTH.PebbleMultiplier.dll` and `OTH.PerformanceTuning.dll` from the release to `BepInEx/plugins/`. To update, quit the game first and overwrite the DLLs you have: your settings files are kept. From v0.2.1, `OTH.GarageStatistics.dll` and `OTH.ModSettings.dll` changed, `OTH.PerformanceTuning.dll` is new, and `OTH.PebbleMultiplier.dll` is the same file.
3. Launch the game. `BepInEx/LogOutput.log` shows `Garage Statistics 0.3.1 loaded in game ...`, `Mod Settings 0.3.0 loaded in game ...`, `Performance Tuning 0.1.0 loaded in game ...` and `Pebble Multiplier 0.2.0 loaded: pebble gains x2`, or the multiplier you set.
4. Press F9 in the main menu: the panel lists every mod and its settings. The "Mods" button of the pause menu and of the game's settings menu opens it too.

Each mod's settings, controls and log lines are in the [README](../README.md). The pebble multiplier is set in that panel, or in `BepInEx/config/oth.pebblemultiplier.cfg`: since 0.2.0 it is no longer on OTH Mod Manager's MODS page (F7), which our mods do not need. If you had switched it off on that page, it is on again: turn the mod off in the panel, or set the multiplier to 1.

## 3. The other mods we play with

These are other authors' mods, on their pages; we only say which version runs with this release. They are MelonLoader mods: we run them on BepInEx with [MelonBridge](https://github.com/JordanOlivet/MelonBridge) 0.1.0, which loads the MelonLoader mods of the game's `Mods/` folder, without MelonLoader. The mods' pages ask for MelonLoader: do not install it, or turn it off (`disable = true` in `UserData/Loader.cfg`), since MelonBridge takes its place. Install MelonBridge as its page says, then put each mod's DLL in `Mods/`.

| Mod | Version | Author | Page |
|-----|---------|--------|------|
| Better Shadows | 0.10.2 | Winters | [Nexus 84](https://www.nexusmods.com/overthehill/mods/84) |
| Dynamic Weather | 0.15.1 | Winters | [Nexus 96](https://www.nexusmods.com/overthehill/mods/96) |
| Fast Travel | 0.10.0 | Winters | [Nexus 89](https://www.nexusmods.com/overthehill/mods/89) |
| Elevation | 0.1.0 | letulip | [Nexus 127](https://www.nexusmods.com/overthehill/mods/127) |
| Improved Engine Sounds | 0.1.0 | Hansenbansen | [Nexus 131](https://www.nexusmods.com/overthehill/mods/131) |
| Upgrade Refund | 0.1.1 | NyanCat6666, updating panlat's ([Nexus 123](https://www.nexusmods.com/overthehill/mods/123)) | [Nexus 168](https://www.nexusmods.com/overthehill/mods/168) |

Each one loads on the game of 2026-12-22 with BepInEx be.794; none was played since the update of 2026-12-17.

Broken by the update of 2026-12-17, and to be reworked here: Wet World (two game members it uses are gone). Leave it out for now: with its default settings it keeps the ground dry in the rain, which the game wets by itself (measured on 2026-12-23). Its rework is in [the roadmap](ROADMAP.md).
