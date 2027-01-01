# 2027-01-01 — R-30.1 BepInEx and a mod on the Steam Deck

The trial that comes before the launcher (R-30): does BepInEx run on the Steam Deck, with the game's native Linux version and through Proton? On the user's go of 2027-01-01; they launched the game and used the panel, the files were set over SSH.

## Settled with the user

- The launcher: Rust with Tauri; the native version and Proton both handled; only what we develop, MelonBridge included. The Nexus mods stay out, and MelonLoader is not installed, since MelonBridge takes its place.
- Ruled out: C# with Avalonia, as the [Salochi Launcher](https://github.com/Salochi/oth-salochi-launcher) does (MIT, Windows only). Its signed manifest and its own update are worth reading before R-30.2 and R-30.4.

## Measured

Steam Deck, SteamOS 3.9.10, game build 27598189 (the same as on the PC), main menu only. The mod is OTH.ModSettings 0.2.0, the DLL of v0.2.1, built against the Windows interop.

| Run | Version | BepInEx | Mod | Result |
|-----|---------|---------|-----|--------|
| 1 | native | be.788 | OTH.ModSettings | SIGSEGV during the game's start, after the mod loaded |
| 2 | native | be.788 | none | SIGSEGV at the same place, 9 s after the start |
| 3 | native | off (`enabled="0"` in `run_bepinex.sh`) | none | runs, 75 s watched |
| 4 | native | be.794 | none | runs, 200 s watched |
| 5 | native | be.794 | OTH.ModSettings | runs, the panel opened twice from the "Mods" button, clean exit after 103 s |
| 6 | Proton 11.0 | be.794, Windows | OTH.ModSettings | runs, the panel opened from the "Mods" button, watched 90 s after BepInEx's start |

- be.788, the build every mod here is tested on, cannot be used with the native version. Which change between be.788 and be.794 fixes it is not known: the crash dump is readable by root only.
- Panel open, native: mean 0.621 ms and worst 260.7 ms on the first visit, mean 0.114 ms and worst 4.5 ms on the second.

## What the launcher has to handle

- The version installed shows in the game folder: `over the hill.x86_64` is native, `over the hill.exe` is Windows, so Proton on Linux. Steam replaces the game's files when the player changes it, and leaves BepInEx's: the two BepInEx zips share `BepInEx/` and `dotnet/` with different files, so one has to be taken out before the other goes in.
- A Steam launch option is needed on Linux: `./run_bepinex.sh %command%` for native, `WINEDLLOVERRIDES="winhttp=n,b" %command%` for Proton. Typed by hand, it was wrong once (`WINDLLOVERRIDES`), and BepInEx would then not load, with no message.
- Both Steam settings can be set by a program, done once on the Deck: the Proton choice is the game's block under `CompatToolMapping` in Steam's `config/config.vdf`, the launch option is in `userdata/<account>/config/localconfig.vdf`. Steam has to be stopped while they are written, since it writes them again when it closes. In SteamOS's game mode, systemd starts `steam-launcher.service` again at once: it was masked for the time of the edit (`systemctl --user mask --runtime`), then started. Steam kept both settings and downloaded the other version by itself.
- `run_bepinex.sh` must be executable; be.788's zip did not mark it so when extracted on the Deck, later builds do (BepInEx #1420).
- The save moves with the version: `~/.config/unity3d/Funselektor/` for native, the Proton prefix otherwise. Steam moved it by itself. The game rewrites the save at the main menu, with or without BepInEx.

## Not verified

- On the Deck: the other mods, a map loaded, a drive, multiplayer, a game update.
- be.794 on Windows with our mods and MelonBridge, which decides between one build everywhere and one per system.
- MelonBridge on native Linux: its native hooks will not attach, since it loads `dobby.dll` by name and BepInEx for Linux ships `libdobby.so` (read in its code, not run).
- be.788 through Proton.
- A Linux desktop other than SteamOS.
