---
name: oth-mod-build-and-deploy
description: Use when deploying an OTH mod DLL to the game plugins.
category: mod-build
---

# Build an OTH mod DLL with its Game/ layer, then deploy it

Copy into `<game>/BepInEx/plugins/` only a DLL built against the installed game's interop, so its `Game/` layer is inside it.

1. Build with the game folder: `dotnet build oth-mods.slnx -c Release -p:OthGameFolder="<game folder>"`, or set `OTH_GAME_FOLDER`. The build prints `<Mod>: Game/ built against ...`; read that line before copying.
2. Any later check run with a missing game folder (the CI path) overwrites `src/<Mod>/bin/Release/net6.0/<Mod>.dll` with a build where `Game/` is left out. Rebuild with the game folder before copying, whatever ran last.
3. A `Game/` file that uses a game type from an assembly not yet listed needs a `<GameInterop Include="...">` item in the mod's csproj, next to the existing ones (ADR-012). A missing one shows as a compile error on that type.
4. After copying, list the plugins folder with `ls -l` and check the DLL's timestamp is the time of this build, then compare `sha256sum` of the `bin/` DLL and its copy: equal hashes prove the copy is this build.
5. A build with a planted bug (a wrong hook name, to prove a warning) leaves that DLL in `bin/` and, if copied, in `plugins/`. After restoring the source, rebuild or run `tools/check.py` (which rebuilds `bin/`), then copy again. A `grep` of the restored source proves nothing about the DLL.
6. Any source edit after a game run makes that run stale, even a log label. Rebuild with the game folder, copy, check the timestamp, and rerun the command file on the copied DLL; commit only after that run, and quote its log lines as the evidence.
7. A game launched for the user's playtest that stops at BepInEx's first lines, with `BepInEx/LogOutput.log` not growing and the game using almost no CPU, may have its console window in text selection: its title starts with `Sélection`. A click in that console starts the selection, and the program freezes as soon as it writes there. Check the title first (`Get-Process` on the game's window title), then tell the user: press Escape in the black console window, and do not click in it. No mod is at fault; read the mod's log lines only after the game runs again.
