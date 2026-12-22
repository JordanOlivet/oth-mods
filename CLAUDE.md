# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

oth-mods is a workspace to rework the Over the Hill mods nobody maintains, so the user and a friend can keep playing with them across game updates. It is not a modpack: it holds the mods written here, each a native BepInEx 6 IL2CPP plugin, the tools that find what a game update broke, a test mod that drives the game from command files (ADR-011), and the inventory of the installed mods (ADR-001). A third-party mod is reworked as soon as it bothers the two players, in a clean room: a reading agent writes `docs/specs/<mod>.md` from its code, the user reads it and challenges its design, since a rework improves on the original rather than copies it (ADR-018), and a session that never saw that code writes the rework from the spec and that outcome (ADR-010). Each rework ends with a GitHub release: the DLLs built here, and an install note linking the third-party mods still used (ADR-009). C# on `net6.0` (the runtime BepInEx hosts), built with the .NET 11 SDK, against `BepInEx.Unity.IL2CPP` 6.0.0-be.788 (ADR-002); a mod that touches many game members compiles its `Game/` layer against the installed game's interop assemblies, never committed (ADR-012). License: MIT. The repository is private until the first release (R-9), then public: everything in it must be publishable as it stands.

Read first, in order: `docs/STATUS.md`, `docs/ROADMAP.md`, `docs/adr/README.md`, the plan of the subject in progress (`docs/plans/`). Talk to the user in French; code, comments and docs in English.

## Commands

```sh
uv run tools/check.py                         # check: file sizes, ADR numbers, white space, roadmap, ruff, C# build with analyzers, unit tests (before each commit; CI runs it)
uv run tools/check.py --fix-whitespace        # repair what the white space step reports
uv run tools/check.py --update-baseline       # after a file listed in ratchet-baseline.txt shrank
dotnet build oth-mods.slnx -c Release         # build every mod: src/<Mod>/bin/Release/net6.0/<Mod>.dll
dotnet build oth-mods.slnx -c Release -p:OthGameFolder=<folder>   # build against another game folder (or set OTH_GAME_FOLDER); a missing folder leaves every Game/ out, as in CI
dotnet run --project tools/MissingMembers -c Release -- "<game folder>"   # what each installed mod uses that the game no longer has (ADR-008)
uv run tools/codriver.py tests/e2e/<step>.cmd   # send a command file to OTH.CoDriver in the running game, print its replies (ADR-011); -c <command> for one line
uv run tools/game.py launch|stop|run <file>...|backup   # back up the save, launch the game on a desktop of its own, invisible to the user (Steam running), quit it and put the save back, or run a command file between the two and check its '# expect-log:' lines (ADR-013, ADR-015, ADR-023)
uv run tools/game.py restore [<zip>]|keep     # after a run that was cut: put the save of before it back, or keep the save as it is (ADR-023); with a zip, put that backup back
uv run tools/desktop_observer.py <command...>   # run a command (a game.py run) and record what it puts on the user's desktop: foreground changes, windows of the game; exit 1 when the run was not clean (ADR-015)
```

Run: copy a mod's DLL to `<game>/BepInEx/plugins/` and launch the game (the user launches it: they play the test); `<game>/BepInEx/LogOutput.log` shows each plugin's load line. Over the Hill is `C:\Program Files (x86)\Steam\steamapps\common\over the hill`, Steam app 2929250.

## Test levels

| Level | Command | Runs in CI |
|-------|---------|------------|
| unit | `dotnet test oth-mods.slnx -c Release` (in the check): each mod's framework-free core, and the missing members tool on assemblies its tests compile; `python -m unittest discover -s tests/tools` (in the check): the save backup of the Python tools | yes |
| integration | absent: the only seam is the game's IL2CPP runtime, which cannot run outside the game. The end-to-end test stands in. | no |
| end-to-end | manual: install the mod, play what it changes, read `BepInEx/LogOutput.log`; each mod's section of the README says what to look for. From R-7, command files in `tests/e2e/` read the game through the test mod with `tools/codriver.py` while the user plays (ADR-011); their replies and captures are the evidence. A check no eye has to judge runs without the user: `tools/game.py run` launches the game on a desktop of its own, where the user never sees it, clicks through its menus, presses its keys and the buttons of a virtual pad, and quits it (ADR-013 to ADR-017). The look of what a mod draws is judged by the user on the captures. | no: needs the game, a window and a GPU |

## Hot paths

A mod that patches a per-frame method (an `Update`, a `FixedUpdate`, terrain or render code) adds its hot path here, with how it is measured. OTH.PebbleMultiplier's patch is not one: it runs once per item added to the inventory, a few times per minute of play.

- OTH.GarageStatistics's `Update` (ships): outside the mechanic menu, one test; in it, the visibility tests, one `PeekState()`, the keys and pad buttons and, in `LateUpdate` while the CoG marker shows, its projection and dashes per frame (the ground from the wheel contacts every 0.5 s), and the card rebuilt only when an event or a retry timer asks. It times itself: `Update cost in the mechanic menu: N frames, mean X ms, worst Y ms` after each menu visit, and the same outside the menu every 300 s. Measure: read those lines after `uv run tools/game.py run tests/e2e/e10-marker.cmd` (the marker included). On 2026-12-20, `Update` and `LateUpdate` timed together: 1380 frames in the menu, mean 0.120 ms, worst 50.4 ms (the frame that builds the card); `Update` alone, before the marker moved to `LateUpdate`, gave mean 0.108 ms, worst 41.0 ms; `e6-card.cmd`, before the marker and the controls, gave mean 0.033 ms, worst 32.7 ms.
- OTH.CoDriver's `Update` (development only, never shipped): a clock check each frame, the inbox listed four times a second, and the commands while some are pending. It times itself: `state` gives the current window's frames, mean and worst (`codriver.updateMeanMs`, `codriver.updateWorstMs`), and the log gives them every 300 s (`Update cost over the last 300 s: ...`). Measure: read both, idle and while a command file runs.

## Architecture

- `src/<Mod>/`: one BepInEx plugin per project, its framework-free core apart from its Harmony patches.
- A mod built on the game's interop (ADR-012) splits its project in `Core/` (pure: no game, Unity or BepInEx type) and `Game/` (the rest, the plugin class included), and lists the interop assemblies it uses as `GameInterop` items. `Directory.Build.props` finds the game folder, `Directory.Build.targets` references those assemblies or leaves `Game/` out, and links `build/NullableAttribute.cs` into `Game/`.
- `tests/<Mod>.Tests/`: xUnit, `net10.0` or later, touching only the core, so BepInEx is never loaded.
- `tools/`: the check, and the tools run on the developer's machine (`net10.0`).
- `stubs/`: compile-time stand-ins for third-party APIs a mod calls, never shipped.
- OTH.PebbleMultiplier: `PebbleMath` is its core (the count to add); `MoneyPatch` is the Harmony prefix on `PlayerInventory.AddItem(uint, int, bool, bool, ProfileSave)` (ADR-005); `ConfigWatcher` reloads the configuration file when it is saved (ADR-006); its entry's `ModSettingTag` describes it to OTH.ModSettings (ADR-020, ADR-022).
- OTH.GarageStatistics, the performance card of the mechanic menu, reworked from `docs/specs/OTHCarStats.md` (R-7): its core holds the car as plain data and its stats (`CarSpec`, `EngineCurve`, `CarLayout`, `SpecSanitizer`, `PhysicalStatsCalculator`, `StatScale`, `DisplayFormat`), the parts' effects (`SpecDelta`, `PartDeltas`, `MountedGroups`, `MaxedCar`), which car the card shows (`CardSubject`), the card's models and their layout as a display list of named boxes and texts (`CardModels`, `DrivingModels`, `CardLayout`, `DrivingLayout`, `SchematicLayout`, `CardFooter`, `CardMetrics`), the drawn sprites' pixels (`DrawnSprites`), the controls (`ControlNames`, `TapHold`, `CardControlState`), the CoG marker's placement (`CogMarkerLayout`, `CameraChoice`), `GlyphFallback` and `ModGuard`. `Game/`: the readers (`Catalog`, `PrefabReader`, `StockCarReader`, `EngineModel`, `EffectReader`, `PartsReader`, `LiveCarFinder`, `LiveCarReader`), `ScaleBuilder`, `MerchantHooks` (the postfixes on `StateMerchantMenu`), `CardController` (one menu visit), `CardSource`, `GarageSettings`, `CardInput`, `PadIcons` and `CardControls` (keys, pad, hints, the remembered entries), `CardStyleReader`, `CardView` and `DrawnSpriteTextures` (the Unity objects), `CogMarker` (the overlay over the car), `GarageComponent` (the frame). The card's objects carry stable names (`OTH.GarageStatistics.Card`, `Bar.TopSpeed.Value`), so a command file reads them with `ui`.
- OTH.CoDriver, the test mod (ADR-011, development only): its core is `Command` (a line), `Runner` (the queue, the waits, the replies through `IGameProbe`), `WaitCondition` and `StatePath` (Rehearsal's path and comparison rules), `Reply` (the outbox's JSON line), `PadFamily` (a pad family's Input System layout), `FrameRate` and `UpdateCost`. `Game/`: `Mailbox` (the folder `<game>/BepInEx/codriver/`: `inbox/`, `outbox.jsonl`, `shots/`), `GameProbe` (`state`, captures), `UiDump` (`ui`), `UiClick` (`click`), `KeyPress` (`key`, through the Input System), `PadPress` (`pad`, a virtual pad, ADR-017), `MousePress` (`mouse`), `InputStateWriter` (the state events they queue), `Driver` and `DriverComponent` (the frame, `quit`). `UiPath` (core) names an object: its name, then `/` steps down its children, by name or `#n`. Commands: `state`, `ui <path>`, `click <path>`, `key <name>` (a key of the Input System's `Key` enumeration, held 0.1 s), `pad <button> [seconds]` (a button of the virtual pad named as `Gamepad`'s property, `rightStickButton`, held 0.1 s or the seconds given), `pad device <xbox|playstation>` (the virtual pad's family, Xbox until set), `type <text>` (characters, for what listens to text input), `mouse <0 to 1> <path>` (the left button held 0.1 s over the object, that far across it) and `mouse over <path>`, `quit`, `screenshot <name>`, `wait seconds <s>`, `wait until [timeout] <path> <value>`, the path through the `state` reply or `ui.<object name>.<field>`. `tools/codriver.py` sends a file and waits for its replies; the files of each step are in `tests/e2e/`.
- `tools/check.py`: the check (ADR-003).
- `tools/game.py`: launches and stops the game for a check without the user (ADR-013); `tools/game_desktop.py` holds its Win32 calls: the desktop the game runs on, the process started there, the windows of a process on the caller's desktop (ADR-015). `tools/save_backup.py` backs the player's save up before a run and puts it back after (ADR-023). `tools/desktop_observer.py` measures that a run stays invisible.
- `tools/MissingMembers/`: the missing members tool (ADR-008). Pure core: `NameMapper` (MelonLoader's `Il2Cpp` names onto BepInEx's), `GameIndex` and `Checker`; Cecil readers: `GameIndexReader` (the interop), `ModScanner`, `HarmonyPatches`, `ReflectionCallScanner` (follows the IL stack) and `ReflectionTargets` (what the constants passed to `AccessTools`, `Type.GetType` and `System.Type`'s lookups name). Tested in `tests/MissingMembers.Tests` on assemblies Roslyn compiles in a temporary game folder.
- `docs/specs/<mod>.md`: a third-party mod's clean-room spec, its behavior without its code (ADR-010).
- `docs/inventory.md`: the installed mods, their source, license, state after the last game update, and what is done about each (R-4).

## Departures from the global rules

- The first commits went straight to `main`, with the user's agreement: an empty repository had nothing to review against.

## Gotchas

- The mechanic menu's garage shows a copy of the car (`StateMerchantMenu.dummyChosenCarGameObject`, `Car_<Id>_Dummy(Clone)`, layer 16, which `Main Camera` sees), not the live car, which is on layer 7 hundreds of metres away: anything drawn over the car in the menu takes the live car's local point into the copy's frame (the two frames match, journal 2026-12-19-r7-othcarstats, E.10).
- Restoring `BepInEx.Unity.IL2CPP` needs the Samboy feed besides the BepInEx feed (a Cpp2IL development build); both are in `nuget.config`.
- `net6.0` is out of support: the SDK's warning is turned off (`CheckEolTargetFramework`), or it would fail the build.
- The game's `UnityEngine.CoreModule` interop declares a public `System.Runtime.CompilerServices.NullableAttribute` without the constructors the compiler needs: any nullable code fails with CS0656 once it is referenced. `build/NullableAttribute.cs`, declared in source, wins over it; `Directory.Build.targets` links it into every mod built on the interop. `UnityEngine.AnimationModule` declares `IsUnmanagedAttribute` the same way: expect the same fix if an `unmanaged` constraint meets it.
- Never commit a game file, an interop assembly, a third-party mod or decompiled code: `.gitignore` refuses every `*.dll` (ADR-002, ADR-010).
- A session that read a mod's decompiled code or source, or the reading agent's transcript, never writes that mod's rework: hand the spec to a new session (ADR-010).
- The game folder is not a repository: mods are built here and copied there.
- MelonLoader mods name game types with an `Il2Cpp` prefix (assembly `Il2CppFusion.Runtime`, namespace `Il2Cpp` for the global one), and `MelonLoader/Il2CppAssemblies` is stale: MelonBridge runs them on BepInEx's interop, so check them against `BepInEx/interop`.
- Il2CppInterop's `XrefScanner.UsedBy` misses callers: it listed no reward among `AddItem`'s callers, yet meteorites and point of interest rewards call it. Trust a run in the game over a static scan.
- `XrefScanner.XrefScan` (the callees of a method) crashed the game with an `AccessViolationException` on `PointOfInterestReward.UnlockReward`. Do not run it from a plugin.
- To find which game method changes a value, hook the candidates with a generic Harmony prefix and postfix (`MethodBase __originalMethod`, `object[] __args`, `out int __state`) and log the value before and after: that is how the pebble gain path was found (journal 2026-12-04-pebble-multiplier-bootstrap).
- Unity's Input System names a `Gamepad` control otherwise than its C# property: `selectButton` is the control `select`, `rightStickButton` is `rightStickPress`. A lookup by name (`TryGetChildControl("selectButton")`) finds nothing and the button never reads pressed: read a pad button through its property (journal 2026-12-19-r7-othcarstats, E.8).
- OTH.CoDriver presses keyboard keys and the buttons of a virtual pad, Xbox or PlayStation, inside the game's Input System (ADR-014, ADR-017); a real pad stays the user's pass. A key cap shows the keyboard layout's name of the key: "&" for `Digit1` on the developer's AZERTY keyboard, so an e2e file checks a hint's label, not its cap's character.
