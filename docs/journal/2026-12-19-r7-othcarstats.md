# 2026-12-19 — R-7 OTHCarStats rework, with the test mod's base

The first clean-room rework (ADR-010) and the test mod's base (ADR-011). OTHCarStats 1.0.1 (KoZi, Nexus page 95) is broken since the 2026-12-17 game update: its stats card fails at each opening of the mechanic menu, on `InventoryUtility.GetAllMountedParts(CarInfo)`, gone.

## Spec

- A reading agent decompiled `Mods/OTHCarStats.dll` in the scratchpad, read its README, changelog and license, ran the missing members tool, and wrote `docs/specs/OTHCarStats.md` (475 lines, 17 features F1 to F17). It deleted the decompiled folder (sources, interop decompiled, ilspycmd) and its absence was checked. Its report to the orchestrating session held no code.
- The orchestrating session read the spec only, never the decompiled files nor the reading agent's transcript, and scanned the spec for code-like text (`=>`, statement ends, braces, `if (`, code fences): none.
- The reading agent's leads: `InventoryUtility.GetMountedPlacements(CarInfo)` and `VehicleCustomizationController.GetMountedPlacements()` likely replace the two gone members (confidence high on the replacement, medium on the exact contents). The original patches no per-frame game method: Harmony postfixes on `StateMerchantMenu` only; its own `Update` runs each frame but does almost nothing outside the menu.

## Decided with the user

- The user read the spec's outline and signs it off.
- The unknowns (spec section 11) are settled by assumption: the rework chooses what makes it work as the players want, when it meets one, and the journal records each choice.
- The first release holds every feature except F12 (state kept across visits: pinned marker, last compared car) and F13 (CSV export and diagnostic lines behind `EnableDataDump`). F13 only if the rework needs it to test or debug; otherwise the test mod reads what a test needs.

## Handover

- The implementation is written by a session that never saw the original's code (ADR-010): the orchestrating session read only the spec, and still handed over to a new one, as `CLAUDE.md` asks.
- The implementing session may open: the spec, the game's own types in `BepInEx/interop`, the game's `BepInEx/LogOutput.log`, the original's public README at the game root, the missing members tool's output. Never: `Mods/OTHCarStats.dll` decompiled by any tool, a decompiled copy, the earlier sessions' transcripts.
- The game log is an allowed source, and its stack trace of the failure (2026-12-19, lines 203 to 207) names five classes and methods of the original. The implementing session saw those names while confirming the failure. The rework's structure comes from the spec and is named on its own.
- The original `Mods/OTHCarStats.dll` still loads through MelonBridge: it is renamed `*_disabled` while the rework's card is tested, with the user's agreement (their game folder).
- The user launches the game and plays the tests (`playtest-handoff`). One PR for R-7, reviewed before it; the user merges. R-9, the first release, comes after.

## Plan

Status: validated by the user on 2026-12-19. D.1, D.3 and D.4 as recommended; the user named the rework (D.2), has a gamepad (D.5), and put F12 back in the first release.

### Goal

A native BepInEx plugin that shows the performance card of the spec in the mechanic menu again, with every feature except F13 and F17, and the base of a test mod that lets a script read the game's state, read what a mod draws and take a capture.

### Findings (read-only scouting, 2026-12-19)

- The two replacements exist in the current interop: `InventoryUtility.GetMountedPlacements` and `VehicleCustomizationController.GetMountedPlacements`. The 14 hooked `StateMerchantMenu` methods are there by name.
- Every game type of the spec, the `VehiclePhysics` namespace included (285 types), is in `BepInEx/interop/Assembly-CSharp.dll`. The Unity side needs about ten more interop assemblies: `UnityEngine.CoreModule`, `UnityEngine.UI`, `UnityEngine.UIModule`, `UnityEngine.PhysicsModule`, `UnityEngine.ScreenCaptureModule`, `Unity.TextMeshPro`, `Unity.InputSystem`, `Unity.Addressables`, `Unity.ResourceManager`, `Unity.Localization`, `Fusion.Runtime`, and `Il2Cppmscorlib` for the IL2CPP collections.
- The rework touches about 45 game types and 170 of their members (spec section 7), and about 50 Unity types. ADR-002 finds game types by name at run time, which fits a mod with three members (OTH.PebbleMultiplier) and not this one; it says itself that "a mod that touches many game members may reopen this decision with a new ADR".
- The game's log of 2026-12-19 holds the original's scale line: 21/21 cars, top speed 14.85..36 km/h, power/weight 13.36..27.43 kW/t, climb 32.65..55.59 deg, handling 0.15..0.71, offroad 0.15..1. It is an oracle for the rework's formulas and readers: the same game, the same numbers expected.
- `System.Text.Json` ships in the game's `dotnet` folder, so the test mod writes its JSON lines with the runtime's own writer.
- The check builds `oth-mods.slnx` and runs its tests; CI runs the same command on Ubuntu, without the game.

### Decisions, settled with the user

- D.1 How the rework compiles against the game's and Unity's types (a new ADR-012, amending ADR-002). Decided: reference the interop assemblies of the installed game at build time, from a game folder property (default: the Steam path, overridable by an environment variable). The project keeps one layout: `Core/` (pure, no game type) and `Game/` (everything that touches the game or Unity). Where the interop folder is absent, as in CI, `Game/` is left out of the build with a line that says so: CI still compiles `Core/` and runs its tests, and so proves `Core/` uses no game type. Nothing from the game enters the repository. Rejected: (b) hand-written stubs of each interop assembly (ADR-007's way, about a dozen stub projects and 1,500 to 2,000 lines mirroring the game's and Unity's declarations, growing with every rework; CI compiles everything, but against our own claims: a stale stub, or an enum value the game renumbered, compiles and fails only in the game); (c) reflection by name as ADR-002 (no compile check on about 400 members, and a UI built through reflection). With the way decided the compiler is the first missing members check after a game update, and the release DLL is built on the user's machine.
- D.2 The rework's name: `OTH.GarageStatistics`, the user's choice (id `oth.garagestatistics`, configuration `BepInEx/config/oth.garagestatistics.cfg`). Proposed and not kept: `OTH.SpecSheet`, `OTH.GarageCard`, `OTH.CarSheet`.
- D.3 The test mod's name: `OTH.CoDriver` (id `oth.codriver`): the co-driver reads the notes to the driver. Proposed and not kept: `OTH.Stagehand`, `OTH.TestDriver`.
- D.4 F17 (migration of the original's old default keys) is dropped: the rework has a configuration file of its own, with no old value to migrate. The `KeysMigrationVersion` entry goes with it.
- D.5 The user has a gamepad: the pad controls (F10) are tested in the game.
- D.6 F12 is in the first release, on the user's word at the plan's validation: it reverses the earlier choice above ("Decided with the user"). F13 stays out.

### Assumptions (spec unknowns and scope, settled as agreed)

- A.1 F12 as the spec gives it: `CogMarkerPinned` and `LastCompareCarId` are entries the mod writes, read at each menu open and saved at menu close when they changed; the card tab and the comparison's on or off state stay in memory for the game session, and the comparison starts off at each game start.
- A.2 Settings: the spec's keys and defaults as BepInEx entries, minus `EnableDataDump` (F13) and `KeysMigrationVersion` (D.4). Values are read from the entries at each use; a hand edit of the file is read at the next start, as the original's README says. No file watcher: nothing asks for one until R-6's configurator.
- A.3 Mounted parts: the keys of `GetMountedPlacements` stand for the lists the gone members returned. The first card test logs them for one car, and the journal records what they hold (cosmetics, default parts).
- A.4 `currentSubMenu` is tested by name: `SelectVehicle` is the car selection screen, every other value follows the live car.
- A.5 No row on OTH Mod Manager's MODS page: the spec has none.
- A.6 Log lines are worded here; the texts on the card are the spec's (section 4.9), which the players already know.

### Layout

- `src/OTH.GarageStatistics/Core/`, pure and unit-tested: the car spec as plain data; physical stats (6.9); the scale, bars, PI and class (6.10); display formats and units (6.11); part deltas and their merge (6.6); the choice of the shown car as a decision over plain inputs (4.3); the card model (rows, texts, tones); the layout as a display list (rectangles and texts with their place, from the style's sizes and a text width function); the schematic's geometry and the pixels of the three drawn sprites; the tap and hold logic, key and pad name parsing, the compare ring; the marker's tag placement.
- `src/OTH.GarageStatistics/Game/`, thin: the Harmony postfixes on `StateMerchantMenu`; the readers (catalog, stock car from its prefab, live car, parts and effects, damage) that fill the plain car spec; the view that turns the display list into Unity objects under the menu; the marker's overlay; the keyboard and pad polling; the plugin and its per-frame component.
- `tests/OTH.GarageStatistics.Tests/`: xUnit on `Core/`.
- `src/OTH.CoDriver/` with the same split: `Core/` (command lines, the reply line, the dotted path lookup and its comparison rules, deadlines) and `Game/` (the inbox poll, the game state, the UI dump, the capture). `tests/OTH.CoDriver.Tests/`.
- `tools/codriver.py`: drops a command file in the inbox (written under another name, then renamed), waits for one reply per command, prints them, exits 1 when one failed.
- Every object the card creates has a stable name (`OTH.GarageStatistics.Card`, `Bar.TopSpeed.Value`): the test mod reads the card by those names, with no reference between the two mods.

### The test mod's base (ADR-011)

- Folder: `<game>/BepInEx/codriver/`, with `inbox/`, `outbox.jsonl` and `shots/`. Active whenever the plugin is installed; it is installed on the developer's machine only and no release ships it.
- The inbox is read four times a second; one reply line per command: `file`, `line`, `cmd`, `ok`, then its fields; a failed command gives `ok: false` and `error`.
- `state`: the scene, the top game state's type, the frame count and fps, and the mechanic menu (open, sub-menu, garage).
- `ui <object name>`: whether that object exists and is active, its screen rectangle, and every active text under it: its path, its text.
- `screenshot <name>`: the frame to `shots/<name>.png`; the reply comes once the file exists.
- `wait seconds <s>`, and `wait until [timeout] <path> <value>` over `state` (`state.merchant.open true`) or a UI dump (`ui.OTH.GarageStatistics.Card.Header.PI 512`), with Rehearsal's comparison rules; it fails at the deadline with the value it had.
- Not in the base: input injection (`key`, `click`) and `quit`. In v0.1.0 the user plays the navigation and the keys while the script waits on what the screen shows, then reads and captures. A later rework adds injection when it needs it.

### Steps

Each step is one commit, or a few, that build and pass the check. Steps with "in the game" end with a handover to the user (`playtest-handoff`).

- [x] E.1 Docs: ADR-012 (D.1) and its line in the index, where ADR-002 is marked amended.
- [x] E.2 Build: the game folder property, `Game/` left out without the interop, the check's line that says which case ran; `CLAUDE.md`.
- [x] E.3 OTH.CoDriver's base and `tools/codriver.py`. In the game: `state`, `ui` on a game object, a capture.
- [x] E.4 OTH.GarageStatistics's core: car spec, physical stats, scale, bars, PI, class, formats. Unit tests on hand-computed cases.
- [x] E.5 Readers: catalog, stock cars from their prefabs, the scale. In the game: the scale line compared with the original's (21/21 cars and the five ranges above).
- [x] E.5a The game driven without the user: launch, `click`, `quit`, `key` (ADR-013, ADR-014), the path to the garage, E.5's check run alone (`tests/e2e/e5a-scale-alone.cmd`, passed 2026-12-20).
- [x] E.6 Hooks, visibility, the card's frame, header and Performance tab for the live car (F1 to F4), robustness (F15), glyph fallback (F16). In the game, with the original renamed `*_disabled`: the card on the live car, read by `ui` and a capture.
- [x] E.7 Parts: mounted placements, the owned configuration, the car selection screen (F6), the upgrade preview (F5), the refresh after a purchase (F14). In the game.
- [x] E.7a OTH.CoDriver: a failed command ends its file (an ADR amending ADR-011 and ADR-013), so a `wait` can guard a key that writes to the save; then the equip of F14 back in `tests/e2e/e7-parts.cmd`. Decided by the user on 2026-12-20, after E.7.
- [x] E.8 Comparison (F7) and its car remembered (F12), controls and footer hints on the keyboard and the pad (F10), units (F11). In the game. The pad pass played by the user (D.5), 2026-12-20.
- [x] E.9 The Driving tab and its schematic (F8). In the game.
- [x] E.10 The CoG marker (F9) and its pin remembered (F12). In the game; the pad's hold waits for E.10a.
- [x] E.10a R-18: OTH.CoDriver's `pad` command, a virtual gamepad, then the pad checks of E.8 and E.10 run without the user. Decided by the user on 2026-12-20, after E.9.
- [x] E.11 README section with the credit to OTHCarStats, `CLAUDE.md` (architecture, hot paths, test levels), `STATUS.md`, the roadmap's box; the `codriver-game-command-files` skill taught the `pad` command (the user's word, 2026-12-20); the review by an agent without this context; the PR.

### Test levels

- Unit: `Core/` of both mods, in the check and in CI. Every formula of section 6 has a test; the layout's display list is tested on positions the spec gives.
- Integration: absent, as `CLAUDE.md` says.
- End-to-end: a command file per step under `tests/e2e/`, run with `tools/codriver.py` while the user navigates; its replies and captures are the evidence. The look of the card (fonts, cloned backgrounds, the schematic, the marker) is judged on the captures by the user: no test reaches it.
- Per-frame cost (a new hot path: both mods have an `Update`): each mod times its own `Update` and logs the mean and the worst, in and out of the menu for OTH.GarageStatistics. `CLAUDE.md` "Hot paths" gets the entry and that protocol.

### Risks

- An interop call that behaves unlike its signature: the synchronous Addressables load, the standalone `VehiclePhysics.Engine`, a generic instantiation missing from the game's binary. E.5 meets them early, and the original's scale line says whether the numbers are right.
- What `GetMountedPlacements` holds (A.3): seen at E.7.
- Size: about 5,000 lines under the 600-line threshold per file, over several sessions; each step ends committed, and the journal carries the state from one session to the next.
- Multiplayer: the card reads the local player's car only. It is tested alone; a session with the friend is a control pass, "not verified" until played.
- The first open of the menu stalls about 0.8 s (21 prefabs loaded at once), as the original did. Kept as is in v0.1.0.

## Implementation

The implementing session never saw the original's code; it started at E.1 from the handoff of 2026-12-19, whose lasting points follow.

- Facts for the implementation: `System.Text.Json.dll` is in the game's `dotnet` folder. The game's `BepInEx/plugins` holds `MelonBridge`, `OTH.PebbleMultiplier.dll` and `Salochi`; OTH Mod Manager (`OTH.Core.dll`) is not installed. An interop type's member names: `uv run --with dnfile==0.15.1 python -I ~/.claude/skills/bepinex-il2cpp-patch/scripts/list-interop-types.py <assembly.dll> <TypeName>...` (names only, no signatures).
- Traps carried: a component Unity calls each frame needs the `(IntPtr handle) : base(handle)` constructor and `AddComponent` from the plugin; HarmonyX cannot be constructed on the tests' runtime (.NET 10), so it stays out of `Core/`; close the game before copying a plugin DLL; `CLAUDE.md` "Hot paths" gets its entry at the first step that adds an `Update`.

### E.1 ADR-012

- ADR-012 records D.1 and amends ADR-002. The environment variable is `OTH_GAME_FOLDER`, the MSBuild property `OthGameFolder`, and a mod lists the interop assemblies it uses as `GameInterop` items, so it references only those.

### E.2 Build on the game's interop

- `Directory.Build.props` sets `OthGameFolder` (`-p:`, then `OTH_GAME_FOLDER`, then the Steam path), `OthInteropFolder` and `OthInteropAvailable`. `Directory.Build.targets` turns a project's `GameInterop` items into references with `Private=false`, or removes `Game/**` from the compilation, and prints one line per project before compiling: `<Mod>: Game/ built against <folder>` or `<Mod>: Game/ left out, no game interop at <folder>`. The check shows that line in its build step; `*.targets` joined the white space pathspecs.
- `OTH.CoDriver` starts here as the first consumer: its project, and a `Game/Plugin.cs` that logs its load line with `Application.version`. Its core and its commands come at E.3.
- Found: the game's `UnityEngine.CoreModule` interop declares a public `System.Runtime.CompilerServices.NullableAttribute` with no constructor the compiler can use, so the first build failed with CS0656 on every nullable-annotated member. A scan of the 207 interop assemblies for public types of that namespace found it and `UnityEngine.AnimationModule`'s `IsUnmanagedAttribute`, nothing else. `build/NullableAttribute.cs` declares the attribute in source, which the compiler prefers over an imported type; `Directory.Build.targets` links it into every mod built on the interop. Recorded in `CLAUDE.md`'s gotchas.
- Verified: `uv run tools/check.py` passes with the interop (`OTH.CoDriver: Game/ built against C:\Program Files (x86)\...\BepInEx\interop`) and with `OTH_GAME_FOLDER=C:/no/such/game` (`Game/ left out`), 7 steps each; `-p:OthGameFolder=C:/no/such/game` gives the same as the variable. The DLL's output folder holds no interop assembly. A file planted in `Core/` that names `UnityEngine.Application` fails the build without the game (CS0103), so CI catches a game type in `Core/`; the file was removed.

### E.3 OTH.CoDriver's base

- Core: `Command` parses a line; `Runner` queues the commands of each file and answers them in order, a waiting command (a wait, a capture being written) holding the ones after it; `IGameProbe` is its platform boundary, faked in the tests; `WaitCondition` and `StatePath` follow Rehearsal's rules; `Reply` writes the outbox line with the runtime's `Utf8JsonWriter` (NaN and infinities as `null`); `FrameRate` and `UpdateCost` measure the frame and the mod's own `Update`. 46 unit tests; each test method was seen failing once, by planting bugs in every core file (a script swapped 25 lines, then two more for the two tests the first pass left green), then restoring them.
- Game: `Mailbox` (inbox, outbox, shots), `GameProbe`, `UiDump`, `Driver`, `DriverComponent`, `Plugin`. It compiled against the interop at the first try, analyzers included.
- Choices made here: a `wait until` path runs through the `state` reply as in Rehearsal (`merchant.open`, no `state.` prefix), or is `ui.<object name>.<field>`, split at the last dot so object names keep their dots; the fields are those of the `ui` reply (`exists`, `active`, `text`). Two texts that both read as numbers compare by value, so a UI text `512` matches `512.0`. A wait reads the game at most every 0.1 s; a capture fails after 10 s. `merchant` in `state` is the mechanic menu while it is the top state (`PeekState`), with its UI object's name (`context`), `subMenu`, `garage` and `focused`; under a popup it reads `open: false`. `ui` finds the object by name among every loaded object, an active one first, and gives its rectangle in screen pixels from the top left, as in a capture.
- `tools/codriver.py` writes `<stamp>-<pid>.part`, renames it `.cmd`, follows `outbox.jsonl` from its size before the drop, prints the replies to its file, and exits 0, 1 (a failed reply, a timeout) or 2 (the file was not taken within 10 s: the game or the mod is not running).
- `CLAUDE.md`: its commands, architecture, end-to-end level, and its hot path with the measure (`state.codriver` and the log line every 300 s).
- Verified in the game on 2026-12-19 22:48, the user navigating: `uv run tools/codriver.py tests/e2e/e3-codriver-base.cmd` gave 6 replies, 0 failed. `state` in the main menu: scene `2_MainMenu`, top state `StateMainMenu`, 60 fps, 3840x2160. `ui OTH.NoSuchObject`: `exists: false`. `wait until 300 merchant.open true` answered when the user opened the mechanic menu: scene `FusionLevelLoader`, top state `StateMerchantMenu`, `context: MerchantMenu(Clone)`, `subMenu: SelectVehicle`, `garage: true`, `focused: true`. Both captures were written (3840x2160 PNG, about 9 MB), and the menu capture shows the garage's vehicle screen. Then `ui MerchantMenu(Clone)`: active, rect 0,0 3840x2160, every text under it with its path (`Title` = `Personnalisations`, price texts), and `subMenu` followed the user to `CosmeticUpgrades`.
- The mod's `Update`: mean 0.013 ms over 518 frames in the main menu (worst 1.078 ms), mean 0.025 ms over 2,955 frames to the menu (worst 25.33 ms, a single frame, during the scene load or the take of a command file: not told apart).
- The log showed no error of OTH.CoDriver, but two Il2CppInterop warnings at load: the `Driver` property of the injected component has a managed type Il2Cpp cannot expose. It is now marked `[HideFromIl2Cpp]`; not verified in the game yet (the new DLL is copied at the next game close).

### Session close (2026-12-19)

- Commits: `e1317f4` (E.1, ADR-012), `d17dbc6` (E.2, the build), `20dc5d6` (E.3, OTH.CoDriver's base), `d0a7d85` (E.3, `[HideFromIl2Cpp]` on the component's driver).
- Not verified: the Il2CppInterop warnings gone at load (`d0a7d85`): the game was running, so the game's `BepInEx/plugins/OTH.CoDriver.dll` is still the build of `20dc5d6`. Copy the new one at the next session's start, the game closed, and read the load lines.
- Not done yet: the review of the branch's diff, planned at E.11 before the PR. `STATUS.md` is rewritten at E.11 too, when the rework's state changes.
- Next: E.4, OTH.GarageStatistics's core, from the spec's sections 6.9 to 6.11.

### E.4 OTH.GarageStatistics's core

- A new session took E.4 from the handoff of 2026-12-19, never having seen the original's code. At its start, the game closed, it copied the `OTH.CoDriver.dll` of `d0a7d85` (with `[HideFromIl2Cpp]`) into the game's `BepInEx/plugins`; the load lines are read at the next launch.
- `src/OTH.GarageStatistics/` starts with `Core/` only, no package and no `GameInterop` item: BepInEx and the interop come with `Game/` at E.5. `CarSpec` is the car as plain data (SI units, the car's frame, null for an optional value the reader lacks: speed limit, low range, tire width, winch range); `SpecSanitizer` (6.9's fixes, each described so the game layer warns once per cause); `PhysicalStatsCalculator` (6.9); `StatRange`, `StatScale` and `PerformanceBars` (6.10: norm, score, scale, bars, PI, class, and the scale's log line); `DisplayFormat` (6.11); `RowTones` (6.10's preview tones). `tests/OTH.GarageStatistics.Tests/`: 108 cases in 47 methods, on hand-computed cases: a car whose gear speeds come out as multiples of π (240π km/h per unit of ratio), a two-car scale whose ranges and bars are worked out in the test's comments.
- Choices made here, where the spec leaves room: the peaks sample from the curve's first rpm in steps of 10 rpm while at or under the max rpm, with no extra sample at the max rpm; a curve that starts above the max rpm gives no peak (0). The top speed is 0 with no high range gear. A range over the catalog skips values that are not finite (an SSF with a CoG height of 0 is infinite), and is 0..0 when none is left. The sanitizer also drops non-positive gear ratios, as the readers do (6.3), so the core does not trust them. The units setting is trimmed before it is compared. `DisplayFormat` also gives a speed's number alone and the speed unit's name, for the gear chips and their heading (4.8).
- Tests: xUnit needs public test methods, and the core's enums are internal, so a theory takes an enum as `object` and casts it (CS0051 otherwise).
- Verified: `uv run tools/check.py` passes, 7 steps (108 new tests, 46 CoDriver, 27 PebbleMultiplier, 34 MissingMembers). Each test method was seen failing once: a script planted 102 distinct bugs in four batches (stats and sanitizer; scale, bars and PI; formats and tones; then two alone that the first batch's other bugs had masked), ran the tests after each batch, and restored the files; the 47 methods all failed in at least one batch, then the check passed on the restored files.
- Not verified: the numbers against the game. E.5 reads the 21 cars and compares the scale line with the original's.

### E.5 Readers and the scale

- Core: `EngineCurve` (6.2: the rev limiter's ceiling, the sampling rpms, a usable curve, the speed limit), `CarLayout` (6.3, 6.4: range ratios, drive kind, axles from their wheels, ground, lowest corner, bottom from the catalog's bounds), `SpecDelta` (6.6: part deltas, their merge and how one applies to a car; `TireGrip` and the tier modifiers of 6.5), `MaxedCar` (6.6's maxed car), `ScaleSample.Of`. 38 more test cases (146 in all); each new test method was seen failing once: a fifth batch planted 49 bugs in those files and a sixth one more (a neutral effect counted as protection), and the 24 methods of `CarDataTests` all failed.
- Game: `Catalog` (6.1), `PrefabReader` (Addressables, synchronous, released at once), `EngineModel` (a standalone `VehiclePhysics.Engine` on a copy of the tier's settings), `EffectReader`, `StockCarReader`, `ScaleBuilder` and `Plugin`, whose postfix on `StateMerchantMenu.Open` builds the scale at the first opening. The interop's signatures were read with a `MetadataLoadContext` tool in the scratchpad (types only, from the game's own interop). The project lists 10 `GameInterop` assemblies; `Fusion.Runtime`, `Funselektor.FunCore.Runtime` and `UnityEngine.UIElementsModule` are there only because the compiler needs the base types they declare.
- Choices made here: the engine tiers are cached per (`carCategorySetup` name, tier); the front-left wheel is `axles[0].leftWheel`; the fallback load as `Object` of 6.4 is left out until a prefab fails as `GameObject`. A failed car is logged once with its prefab key and left out of the scale.
- First run in the game (2026-12-19 23:14, `tests/e2e/e5-scale.cmd`, 4 replies, 0 failed): 21/21 cars, and four ranges equal to the original's line, printed just after it in the same log; offroad gave 0.16..0.92 against 0.15..1. A temporary diagnostic line per car (not committed) showed ground clearances of 0.58 to 1.23 m and every car a part-time 4x4 with locked differentials and a low range (drivetrain factor 1): the body bottom came from a spare wheel's collider. The search took the first transform named "Collider" in depth-first order, which is `Parts/<Car>_CosmeticParts/Visual/Rear/SpareWheel/.../Collider` on every car; the root has its own direct child "Collider", which the spec means. Fixed: only the root's direct child counts. No unit test reaches it (the prefab hierarchy exists only in the game); the evidence is the second run.
- Verified in the game on 2026-12-19 23:23, the user opening the menu: `Stats scale built from 21/21 car(s) in 1342 ms: top speed 14.85..36 km/h, power/weight 13.36..27.43 kW/t, climb 32.65..55.59 deg, handling 0.15..0.71, offroad 0.15..1`, the original's line to the digit. The catalog line: 21 item(s), 21 usable. No warning of OTH.GarageStatistics.
- Verified at the same launch: OTH.CoDriver's two Il2CppInterop warnings about `get_Driver`/`set_Driver` are gone (`d0a7d85`).
- The scale took 770 to 1342 ms over three launches, the original's line 84 to 112 ms in the same launches, after the rework's: the rework reads every prefab first, so the original likely found the assets already loaded. Not measured apart; the stall is once per session, at the first menu opening. To look at again when the original is disabled (E.6).
- The game's `BepInEx/plugins/OTH.GarageStatistics.dll` is still the diagnostic build of this step: copy the committed one at the next start, the game closed.

### Plan change: the game driven without the user (E.5a)

- The user asked on 2026-12-19, after E.5, that a test which needs no human eye run without them: the session launches the game, reaches the mechanic menu, reads the log and closes the game. This reverses the plan's "not in the base: input injection and quit" (ADR-011, section "The test mod's base"). E.5a comes before E.6, in a new session: a tool that launches the game and waits for OTH.CoDriver's load line, `click` (a UI button by its object name) and `quit` in OTH.CoDriver, the path from the main menu to the garage found with `ui`, and an end-to-end script that runs E.5's check alone. It needs an ADR that amends ADR-011.

### Session close (2026-12-19, E.4 and E.5)

- Commits: `c22b388` (E.4, the core), `fa7c073` (E.5, readers and the scale), `88a932e` (E.5, the body bottom from the root's own "Collider" child, and this journal's E.5 section).
- Verified: the check, 7 steps (146 OTH.GarageStatistics tests); the scale line in the game equal to the original's; OTH.CoDriver's load warnings gone.
- Not done yet: the review of the branch's diff (planned at E.11, before the PR); the `CLAUDE.md` entries of OTH.GarageStatistics (architecture, hot path), planned at E.6 and E.11.
- Next: E.5a, the game driven without the user, in a new session; then E.6.

### E.5a The game driven without the user

Plan validated by the user on 2026-12-19, in a session that never saw the original's code, with one addition: back up the user's save before each launch, so a run that breaks it can be rolled back.

- ADR-013 amends ADR-011: `click <object name>` through Unity's `EventSystem` (pointer click, else submit), `quit` (answer, then `Application.Quit` at the next frame), and `tools/game.py`. Rejected: input from the operating system, calling the game's methods to reach a screen, waiting on the load line of a log BepInEx writes in batches (`InstantFlushing = false`).
- `tools/game.py`: `launch` backs up the save, starts the game through `steam://rungameid/2929250` (the game folder has no `steam_appid.txt`, so the executable alone would go back through Steam), waits for the process (30 s), then for a `state` reply (120 s). `stop` sends `quit`, waits for the process to end (60 s), and kills it with a warning otherwise. `run <file.cmd>` launches, sends the file, stops, then checks the file's `# expect-log: <regex>` lines against the log, read after the game closed so it is flushed.
- The save: `%USERPROFILE%\AppData\LocalLow\Funselektor\over the hill\Steam\<id>\`, whose `Saves` (95 MB: `Player1.json`, fog of war, animals, thumbnails) and `Settings` are backed up; `Screenshots` (658 MB) is not.
- The path from the main menu to the garage is found with `ui` dumps on a game the tool launched, and written into `tests/e2e/e5a-scale-alone.cmd`.
- Test levels: unit for `click` and `quit` in `Runner` (on the fake probe); end-to-end: the run of E.5's check alone is the evidence.
- Risks: the game's buttons may not be Unity `Button`s; intro screens or a profile choice lengthen the path; `Application.Quit` may hang in Fusion (then `stop` kills); the game takes the screen and the sound during a run.

#### Done

- OTH.CoDriver: `click <path>` (`Game/UiClick`: pointer click, else submit, through `ExecuteEvents`; refuses a missing, inactive or non interactable object) and `quit` (the driver calls `Application.Quit` after the frame's replies are written, with a log line). `ui` and `click` take a `UiPath` (`Core/UiPath`): an object's name, then `/`-separated steps down its children, by name or `#n` for the n-th child, because the game's region and area buttons are siblings of one name. The `ui` reply gains `path` (from the scene's root), `components` (type names) and `children` (direct children, inactive ones marked). The plugin sets `Application.runInBackground`, so the game runs unfocused.
- `tools/game.py` (`launch`, `stop`, `run`, `backup`) as planned, plus the user's asks of this session: the save backup before each launch (26 files, 95.2 MB, about 2 s; the 10 newest kept under `%LOCALAPPDATA%\oth-mods\save-backups`), and the game's window sent behind the others with the focus given back to the user's window. `tools/codriver.py`'s `run` takes a longer take deadline, for the launch.
- Bug found by the first launch, fixed with its test: a `state` sent while the game starts hit `GameStateManager.PeekState()` on an empty stack, which throws an `Il2CppException`; the runner caught only argument errors, so the exception left `Update` and the command was lost, its script waiting to the deadline. The runner now answers any exception as a failed reply with its type (`AnswersACommandTheGameFailsUnexpectedlyAndGoesOn`), and `State()` reads `gameStateMachine.stateStack.Count` before peeking. It sits in the same commit as the commands: the two touch the same lines.
- `tasklist` writes in the console's code page (`Information : aucune tâche...`): read as `oem`.
- Tests: 62 CoDriver tests (16 new). Each new one was seen failing: the three click and quit facts before the code; the unexpected exception test before the fix; the wrong argument cases and the `UiPath` tests by two batches of planted bugs in `Runner` and `UiPath`, then restored.

#### Verified in the game (2026-12-19, 23:32 to 23:47, without the user)

- `launch`: ready after 7 to 11 s (the `state` reply, scene `0_Entry`). `stop`: `quit` answered, the game closed within 4 s, `Quitting the game, as a quit command asked` in the log.
- The focus: after a launch and a navigation, the foreground window was the user's (Orca). Windows refused the first hand-back (taken during the splash), the second, once the game was ready, went through.
- The path found with `ui` and `click`, every click answered by `pointerClick` on the game's `UIButtonSelector`: main menu (`StateMainMenu`, `MainMenu(Clone)`) → `click Button - Singleplayer` → region (`StateRegionSelectionMenu`) → `click RegionSelectionMenu(Clone)/Viewport/#0` (the Valhallas) → area (`StateAreaSelectionMenu`) → `click AreaSelectionMenu(Clone)/Viewport/#0` (Emerald Lake) → the game loads `FusionLevelLoader` and shows the lobby (`StateLobbyMenu`, `LobbyMenu(Clone)`, "Préparatifs").
- The lobby opens the garage with a key, F on the keyboard and Y on the gamepad (the user's word), shown as `LabelsGroup/BindingWithLabel_1` "Garage": a label with no click handler. The key reaches `StateLobbyMenu.GarageButtonPressed()` through the Input System. A click cannot go further: the next step needs a decision (below).

#### Open: the last step to the garage

- (a) A `key <name>` command that queues a key press in Unity's Input System (not the operating system's input), so the game's own binding runs: the player's path. Risk: the interop's generic `QueueStateEvent`/`InputState.Change` calls.
- (b) A command that calls the top state's `GarageButtonPressed()`: simple, but it skips the binding, which ADR-013 rejected for reaching a screen.
- Either amends ADR-013 with a new ADR. Then `tests/e2e/e5a-scale-alone.cmd` and its `game.py run`.
- Decided by the user on 2026-12-19: (a), the key through the Input System.

### Session close (2026-12-19, E.5a in part)

- Commits: `ff1e405` (ADR-013 and the E.5a plan), `109a2a5` (click, quit, UI paths, `tools/game.py`, the lost command fixed).
- Verified: the check, 7 steps (62 OTH.CoDriver tests); in the game, launch, stop, the focus kept by the user's window, and the path to the lobby by clicks.
- Not verified: `game.py run` and its `# expect-log:` check (no command file reaches the garage yet); the kill branch of `stop` (`quit` always ended the game).
- The game's `BepInEx/plugins` holds the OTH.CoDriver of `109a2a5` and the committed OTH.GarageStatistics of `88a932e` (the diagnostic build of E.5 is gone).
- Next: the `key` command (a), its ADR, then E.5's check run alone; then E.6.

### E.5a The garage key (2026-12-20)

#### Done

- ADR-014 amends ADR-013: `key <name>` presses a key of the Input System's `Key` enumeration in the game's input, holds it 0.1 s and at least one frame, releases it, then answers. `Game/KeyPress`: `StateEvent.From` copies the keyboard's state, `InputControlExtensions.WriteValueFromObjectIntoEvent` writes the key (a float boxed as the interop's `Il2CppSystem.Single`), `InputSystem.QueueEvent` queues it. No generic call over a struct and no unsafe code: the interop's `StateEvent*` is a managed type to C# (CS8500), so its pointer path was dropped. `Unity.InputSystem` joins the `GameInterop` items. The key fails on an unknown name, no keyboard, or a disabled keyboard.
- First version enabled a disabled keyboard (the Input System's default background behavior disables it unfocused): the run with the game behind the user's window found it enabled, so that branch never ran and was replaced by a failure that names the cause.
- `tests/e2e/e5a-scale-alone.cmd`: main menu → Singleplayer → the first region → the first area → the lobby → `key F` → the garage, with E.5's scale line as `# expect-log:`.
- `tools/game.py`: the first run took the screen from the user (a full screen video): Windows refused both `SetForegroundWindow` calls, as a process not in the foreground may not change the focus. `give_focus` now attaches its thread to the input of the foreground window's thread for the call, then checks the foreground and says so; `run` reports, before `stop`, whether the game holds the focus.
- Tests: 66 OTH.CoDriver tests (4 new). The two key facts were seen failing before the command existed (an unknown command); the two wrong argument cases (`key`, `key F G`) by planting `words.Count >= 0`, then restored.

#### Verified in the game (2026-12-20, 00:00 to 00:04, without the user)

- Three `game.py run tests/e2e/e5a-scale-alone.cmd`, each passed in about 35 s: 12 replies, none failed; `key F` answered `control: /Keyboard/f`; then `StateMerchantMenu`, `garage: true`, `subMenu: SelectVehicle`; the log line `Stats scale built from 21/21 car(s) in 790 to 850 ms` with E.5's five ranges.
- The focus, not solved: first run, refused twice (the game took the screen). Second and third, with `give_focus`, the tool printed `focus given back to the previous window` twice and `the game runs behind the focused window` at the end of the file, yet the user saw the game come back to the front during the runs and could hardly reopen their browser: the game takes the focus again after the launch, between the tool's two looks. Open, with the user.

#### Not verified

- The keyboard disabled case (`key` failing): the game unfocused kept its keyboard enabled.
- The kill branch of `stop`: `quit` ended the game each time.

### Session close (2026-12-20, E.5a)

- Commits: `5c2bde3` (the `key` command, ADR-014, `tests/e2e/e5a-scale-alone.cmd`), `c77e68e` (`game.py`'s focus hand-back through `AttachThreadInput`).
- Verified: the check, 7 steps (66 OTH.CoDriver tests); in the game, three passed runs of E.5's check without the user.
- Not verified: the keyboard disabled case of `key`; the kill branch of `stop`.
- The focus, decided with the user on 2026-12-20: a run must be invisible to them (the game opens under the other windows, never takes the focus, never comes to the front). Fixing it on the fly by taking the focus back (`c77e68e`, or a loop that hands it back every 0.25 s) is the wrong way: it fights the symptom. It becomes its own subject, R-16 (`619271e` on `main`), researched and planned before any code; the revert of `c77e68e` is proposed there.
- The game's `BepInEx/plugins` holds the OTH.CoDriver of `5c2bde3`.
- Next: R-16, then E.6.

### E.6 The card on the live car (2026-12-20)

A new session took E.6 from the handoff of 2026-12-20, never having seen the original's code; it read the spec, this journal and R-16's.

#### Done

- Core: `CardSubject` (4.3, steps 1 to 4: which car, live or off the car, or hidden with its retry), `CardModels` (the header and Performance tab's content from a sanitized spec), `CardLayout` (4.4, 4.5, 4.7: tabs, name, class badge, PI, five bars with track and fill, the divider, six data rows, badges, the damage line, the fitting rule, the 600 cap) over `CardMetrics` and `CardColors`, a display list of named boxes and texts (`CardDisplay`); `CarDamage` (6.8's share, the lost torque percent, its line), `GlyphFallback` (F16), `ModGuard` (F15: the first unexpected exception turns the mod off and takes the card down), `UpdateCost`, and `CarLayout.ContactGroundY` (6.4's ground from the wheels' contacts).
- Game: `MerchantHooks` installs the 12 required postfixes or none (F15); `CardController` follows one menu visit (open once its context exists, top state with `PeekState()` and a 1 s back-off when it throws, focus, closed by `Close()` or a dead context, rebuilt on events and retry timers); `CardSource` chooses the car and builds the model; `LiveCarFinder` and `LiveCarReader` read the live car (6.2 to 6.5 on the live objects, its mounted upgrades for the tire tier and the badges, its damage with the undamaged torque cap and speed limit below a multiplier of 0.999); `CardStyleReader` and `CardView` take the description panel's title and body styles, clone its backgrounds and draw the display list with TextMeshPro and `Image`; `GarageComponent` runs the frame under the guard and times it. The setting `Card.Enabled` (`BepInEx/config/oth.garagestatistics.cfg`) is read each frame. `ScaleBuilder` keeps the stock cars it read, so a car off the live car is never read twice.
- `tests/e2e/e6-card.cmd`: the path of E.5a to the garage, then `ui OTH.GarageStatistics.Card` and a capture on the car selection screen, the next two sub-menus by the game's tab key E, then Escape; its `# expect-log:` lines are the hooks, the card's build, a live "Card shows" line and the update cost of the visit.

#### Choices made here

- A car off the live car shows in stock form with " (stock)": its owned configuration needs the inventory's mounted parts, E.7's subject. Units are metric until F11 (E.8). The change column of the bars is kept whenever a preview is possible (a live view off the car selection screen), as 4.7 says, though no preview exists before E.7.
- The hooks are looked up on `StateMerchantMenu` and its base types: in the current game `OnDefocus` is declared on `StateUIPoppableState` only, so its postfix runs for every poppable state and the controller keeps its own menu's.
- A glyph counts as present when the body font or one of its fallbacks has it (`HasCharacter` with fallbacks).
- The styles follow 4.4 literally: the title style is the panel's `TitleText`, which the game draws in upper case, so the car's name shows in capitals.
- The cost of `Update` is logged at the first frame after each menu visit, and outside the menu every 300 s.

#### Found

- The lobby's garage has a live car, found through the local player: the Blast Wagon (catalog id `BlastWagon`). The card: PI 842, class S, bars 66/88/100/89/61, 98 PS, 221 Nm, 2800 kg, "4x4 part-time + low range", 2 gears, 37.8″ (96 cm), Skid plates and Water resistant, no damage line.
- The description panel gives `TitleText` and `DescriptionText` (size 18, so fs = 18), and two backgrounds to clone: `RoundedBlurredBackround` and `OpacityBackground`. The body font has every glyph of F16.
- The game's tab key E goes from `SelectVehicle` to `Tools`, then `PerformanceUpgrades`.
- On the car selection screen the first car (Le Brick) is highlighted, yet the card shows the live car: no highlight reached the controller. Likely cause, not verified: the game selects the first button inside `Open()`, before the Open postfix registers the menu, and the controller drops a highlight for a menu it does not track. E.7 (F6) keeps the last highlight from before the open and checks it in the game. The user's word (2026-12-20): the game has always started the car list on its first car while the car shown behind is the one in use; not a bother. What matters is that the card follows a car the player picks in the list: E.7 checks that.
- Bug found by the first run: the visit's update cost line never came, because the menu closes in a hook between two frames and the frame looked for the close after its own tick. The `# expect-log:` line failed in run 1 and passed in run 2, after the fix.

#### Verified (2026-12-20, 01:07 to 01:11, without the user)

- `uv run tools/game.py run tests/e2e/e6-card.cmd`, run 2: 27 replies, none failed, the four log lines; `ui OTH.GarageStatistics.Card` active, 1094 x 832 px at the top right (x 2610, y 250 on 3840 x 2019), with every text above, the same on the three sub-menus. The captures `e6-card-select-vehicle.png` and `e6-card-next-tab.png` (in `BepInEx/codriver/shots/`) show the card over the garage, on the cloned blurred background.
- `Enabled = false`: the same path, `ui OTH.GarageStatistics.Card` answered `exists: false` three times; the file was set back to `true`.
- F15, a hook missing: a build that also asked for `StateMerchantMenu.NoSuchMethod` logged `Merchant menu hooks not installed, StateMerchantMenu has no: NoSuchMethod. The stats card stays off.` and registered no component; the committed build was copied back.
- The hot path: `Update cost in the mechanic menu: 1212 frames, mean 0.033 ms, worst 32.718 ms`, the worst being the frame that builds the card.
- Tests: 187 OTH.GarageStatistics tests (41 new cases in 27 methods). Each new method was seen failing: three batches of planted bugs (21, 2 and 1 bugs) made all 27 fail at least once, then the files were restored.

#### Not verified

- The look of the card, which only an eye judges: the captures go to the user. Judged after E.6's close: the look is good and reproduces the original mod (the user's word, 2026-12-20, relayed by E.6's session).
- The damage line in the game (the Blast Wagon was undamaged), a popup over the menu hiding the card (the `OnDefocus` path), the top state's back-off when `PeekState()` throws, the guard switching the mod off in the game (unit-tested only), the plain panel fallback (both backgrounds were found), the cost line outside the menu (the runs last under 300 s).
- `Mods/OTHCarStats.dll` stays renamed `OTHCarStats.dll_disabled` through E.10: its card fails since the 2026-12-17 update anyway.

### Session close (2026-12-20, E.6)

- Commits: `96d7796` (E.6, the card on the live car), `d0fea31` (the user's word on the car list's first highlight). On `main`: `c02ad82`, R-17 (the card's design reviewed once it reproduces OTHCarStats', the user's ask).
- Verified: the check, 7 steps (187 OTH.GarageStatistics tests); in the game, `tests/e2e/e6-card.cmd` passed, `Enabled = false`, a missing hook.
- Not verified: the points of E.6's "Not verified" above; the look of the card awaits the user's eye on the captures.
- Not done yet: the review of the branch's diff and `STATUS.md`, both at E.11.
- The game's `BepInEx/plugins` holds the OTH.GarageStatistics of `96d7796` and the OTH.CoDriver of `5c2bde3`; `Mods/OTHCarStats.dll` is renamed `OTHCarStats.dll_disabled`. The game is closed.
- Next: E.7, parts (F5, F6, F14).

### E.7 Parts (2026-12-20)

A new session took E.7 from the handoff of 2026-12-20, never having seen the original's code; it read the spec, this journal and the code of E.6.

#### Done

- Core: `PartDeltas` (6.6: one part's merged delta, unknown on an effect type the card does not know, an engine tier the car lacks or that would drop its speed limiter, a winch the prefab lacks, a lift while the mounted lift is unreadable; the owned configuration, each lift counted from no lift; the mounted lift; the preview of a highlighted part, none when it is mounted or changes nothing), `CarPart` and `PartContext`; `MountedGroups` (6.7 step 3: the best of each group, and what the inventory's parts change on the live car as read, unknown when the car carries a group the inventory lacks). `CardModels.Of` takes the preview car: bars, data rows with their tone, the PI and class after the part, the badges of the preview car, the "effect unknown" flag. `CardLayout` draws them (4.5, 4.7): the change column, the fill up to the lower value and the gain or loss segment, "current → <#hex>preview</color>" in the rows, the PI change left of the badge (the name narrowed), the notice. `Rgba.Hex` writes a color as a tag.
- Game: `PartsReader` reads a part's effects, the inventory's mounted parts (`InventoryUtility.GetMountedPlacements(CarInfo)`'s keys, spec 9), the parts the live car carries (`VehicleCustomizationController.GetMountedPlacements()`'s keys and `GetMountedUpgrades()`), each once by `ItemId`, and whether a car is owned (`GetOwnedVehicles()`). `CardSource` shows the live car following the inventory (6.7 steps 2 to 4: "live", "live+delta", "configured", "live as read"), a car off the live car in its owned configuration or stock with " (stock)" (4.3 step 5), and the preview of the highlighted part off the car selection screen (4.3 step 7). `CardController` keeps a highlight made before the Open postfix and adopts it at the open, and after a part change rebuilds now, then every 0.25 s for 1.5 s (4.1). `MerchantHooks` installs the 2 optional hooks (`OnUpgradeButtonClickOrSubmit`, `PlayMountingResultSound`), a missing one only warning (7). The "Card shows" line gives the preview's PI and bars, or "effect unknown".
- `tests/e2e/e7-parts.cmd`: the path of E.6 to the garage, the card on the list's first car, then the next one, then the performance upgrades with their first part previewed, captures at each step.

#### Choices made here

- A part's `ItemId` is a `uint` in the game; the core keys parts by its text, an opaque id.
- The live view needs both lists for 6.7 step 3; with one missing it is the car as read.
- The parts that count as mounted for a preview are the inventory's, else the car's; with neither, the part counts as not mounted and a lift's effect is unknown.
- The bar's preview segment is at least 2 wide (4.7). With no comparison column the track is 265 wide at fs 20, so one point is 2.65 and the minimum is not reached before E.8; it is not unit-tested on its own.

#### Found

- Assumption A.3 settled: `GetMountedPlacements(CarInfo)` holds every part placed on the car, cosmetics, horn, livery and tool slot included, one key per part; a part placed on the left side shows `[Left]` (`Side_Tractionboard`), the others `[Primary]`. On the developer's save the Blast Wagon has 21 (Engine, Protection, SuspensionLift, Tire, WaterResistance at stage 3, `Winch_4`, `ToolSlot_3` and 14 cosmetics); the other owned cars only their livery. Every effect of those parts is known: the live view's comparison and the owned configurations never fell back.
- The car selection screen's first highlight comes before the Open postfix, as E.6 supposed: with the highlight kept, the card shows Le Brick at the opening (owned, its livery only, PI 618 B), and follows the arrow keys through the list: Le Bull v1 (637 B), Le Ding (620 B), Le Tinny (stock) (613 B, not owned), Le Trailrat (628 B).
- The performance upgrades open with their first part highlighted, `Engine_stage_2` on that save, owned and not mounted: the preview of a lower stage, PI 842 → 785, Top Speed 66 → 49 and Acceleration 88 → 73, Power "98 PS → 90 PS" and Torque "221 Nm → 203 Nm" in the loss color (capture `e7-preview-engine.png`). `SuspensionLift_stage_2` gives 842 → 848 (Handling 89 → 100, Off-road 61 → 56); `WaterResistance_2` changes nothing shown, so no preview.
- In the garage, the live car keeps the parts it carried while the menu is open: right after Engine_stage_2 was equipped, the card showed "live+delta", PI 785, the preview's value, and still did 3 s later; once Engine_stage_3 was equipped back it showed "live", PI 842. The 6.7 step 3 path is what makes the card follow a part there.
- The game's key navigation is not reliable enough for a run that writes to the save: the first run of a file that pressed Enter after one DownArrow equipped `ToolSlot_1`, then `ToolSlot_2`, instead of the engines (the first part was already highlighted, so the arrow went one row down). The save was rolled back: `Player1.json` and its `.bak` were restored from `20261220-013834.zip`, taken just before that run, after the state then was backed up as `20261220-014017.zip`; a diff of the save against the backup shows only the time stamps and the area's time of day, as every run. A failed `wait` does not stop the commands after it, so a guard cannot protect a key that buys or equips: equipping stays out of the committed file.

#### Verified (2026-12-20, 01:36 to 01:41, without the user)

- Exploration on a launched game (`tools/codriver.py` on scratch files): the card on the car list at the opening and through it, the previews above, and F14: Engine_stage_2 equipped with Enter, the card at PI 785 "live+delta" within the 3 s wait; Engine_stage_3 equipped back, PI 842 "live". `Part-change hooks installed: 2/2`.
- `uv run tools/game.py run tests/e2e/e7-parts.cmd`, on the committed build (01:42): 29 replies, none failed, its six log lines ("Le Brick (Brick owned, 1 part(s) mounted, none changing it): PI 618 B"); update cost in the menu 1144 frames, mean 0.054 ms, worst 32.672 ms.
- Tests: 215 OTH.GarageStatistics tests (28 new cases in 23 methods). Each new method was seen failing: four batches of planted bugs (16, 14, 2 and 1 bugs in `PartDeltas`, `MountedGroups`, `CardModel`, `CardLayout`, `CardStyle`) made all 23 fail at least once, then the files were restored and the check passed.

#### Not verified

- The refresh right after a purchase (only an equip of an owned part was played), and which of the two optional hooks fired.
- The "configured" and "live as read" fallbacks of the live view, an owned car configured from performance parts off the live car, and the "effect unknown" notice: no such part or car on the developer's save.
- The equip steps in a command file (above). Proposed: a failed command ends its file in OTH.CoDriver, so a guard can stand before a key that writes to the save.

### Session close (2026-12-20, E.7)

- Commits: `c52c551` (E.7, parts, owned configuration and upgrade preview).
- Verified: the check, 7 steps (215 OTH.GarageStatistics tests); in the game, `tests/e2e/e7-parts.cmd` passed on the committed build, and F14 on an equip played by a scratch file.
- Not verified: the points of E.7's "Not verified" above.
- The user's save: rolled back after the run that equipped the tool slots (E.7, "Found"); the diff against `20261220-013834.zip` shows only time stamps and the area's time of day.
- Decided with the user: E.7a, a failed command ends its file in OTH.CoDriver, before E.8.
- Not done yet: the review of the branch's diff and `STATUS.md`, both at E.11.
- The game's `BepInEx/plugins` holds the OTH.GarageStatistics of `c52c551` and the OTH.CoDriver of `5c2bde3`; `Mods/OTHCarStats.dll` is renamed `OTHCarStats.dll_disabled`. The game is closed.
- Next: E.7a, then E.8.

### E.7a A failed command ends its file (2026-12-20)

#### Done

- ADR-016 amends ADR-011 and ADR-013: when a command answers `ok: false`, the commands after it in its file answer at once `ok: false`, `skipped: true`, `not run: line <n> failed`; the files after it run, one of the same name included. A command file may press a key that writes to the save behind a guard, and when it puts the save back as it found it.
- `Runner` holds one queue per file read, so a failure drops the rest of its own file only; `Reply.Skipped`. `tools/codriver.py` counts the commands not run apart: `codriver: 29 replies, 1 failed, 14 not run`.
- `tests/e2e/e7-parts.cmd` plays F14: on the performance upgrades it equips Engine_stage_2, then Engine_stage_3 back. Each Enter stands behind three guards: the part the game names (`MerchantMenu(Clone)/DescriptionPanel/TitlePanel/TitleText`), the action Enter plays (`MerchantMenu(Clone)/LabelsGroup/Equip/Text`, "Équiper" or "Retirer") and the card's PI (`OTH.GarageStatistics.Card/Content/Header.PI`). The guards hold this save's parts in the game's French: on another save or language the file stops before its first Enter.

#### Found

- An arrow pressed within a second of an equip undid it: Enter on Engine_stage_2, the card at PI 785 at once, then RightArrow about 0.5 s later; Engine_stage_3 then read "Retirer" and the card PI 842 "live", and the save written at the quit still held stage 3. With 2 s between the equip and the arrow the equip stays, through a close and a reopen of the menu. The file waits for "Retirer", then 2 s, before it moves.
- The guard of that first exploration did its work: on Engine_stage_3 it read "Retirer", not "Équiper", and the Enter after it was not pressed.
- From the performance upgrades, one Escape closes the mechanic menu; a second opens `StateExitToMainMenuModal`, which a third Escape closes.

#### Verified (2026-12-20, 14:16 to 14:23, without the user)

- In the game, on the deployed build: a guard that fails (`wait until 2 ...TitleText.text Moteur stage 9`) answered `skipped` for the `key E` and the `state` after it, and the sub-menu stayed `PerformanceUpgrades`.
- `uv run tools/game.py run tests/e2e/e7-parts.cmd` (14:22): 46 replies, none failed, none not run; its seven log lines, among them `Card shows Le Blast Wagon (BlastWagon live+delta via local player): PI 785 S, bars 49/73/100/89/61`; capture `e7-equipped.png` shows "Moteur stage 2" ticked, "Enter Retirer" and the card at PI 785 with Power 90 PS. Update cost in the menu 1675 frames, mean 0.076 ms, worst 31.721 ms. No window of the game on the user's desktop.
- The save after each of the three runs that equipped, compared field by field with the zip `launch` took before it (`20261220-141646.zip`, `-141923.zip`, `-142210.zip`): only `LastPlayed`, the area's hours, minutes and weather differ.
- Tests: 69 OTH.CoDriver tests. The three new methods and the updated `AnswersACommandTheGameFailsUnexpectedly` failed before the change to `Runner` (4 failed, 65 passed). The "same name included" case of `RunsTheNextFilesAfterAFailedOneTheSameNameIncluded` was not seen failing on its own: the method failed on its skipped line before the change.

#### Not verified

- Which of the two optional hooks fired on the equip, and the refresh right after a purchase: still E.7's.

### Session close (2026-12-20, E.7a)

- Commits: `71db7f4` (E.7a: ADR-016, the runner, codriver.py, F14 in e7-parts.cmd).
- The skill `codriver-game-command-files` still says a failed reply does not stop a file (items 3 and 13): its text lives on `main`, where autoharness has uncommitted changes to it; to update once this branch is merged.
- The game's `BepInEx/plugins` holds the OTH.CoDriver of E.7a and the OTH.GarageStatistics of `c52c551`; `Mods/OTHCarStats.dll` is renamed `OTHCarStats.dll_disabled`. The game is closed.
- Next: E.8, comparison (F7), controls and hints (F10), units (F11).

### E.8 Comparison, controls, hints and units (2026-12-20)

The session that did E.7a went on with E.8, never having seen the original's code.

#### Done

- Core: `ControlNames` (the key and pad settings, the key caps' text, the pad buttons' names and sprites, the hold time, spec 4.10 and 5); `TapHold` (4.11); `CardControlState` (the tab and the comparison for the session, the compare ring sorted by id with "off", the remembered car, F12). `CardModels.Of` takes the compared stock car: its value on each bar, its text on each data row that differs, its class and PI, the drivetrain's short form. `CardLayout` draws the comparison row (4.6), the compared column and the marker of the bars, the narrowed data rows (4.7); `CardFooter` lays the hints out and shrinks a row wider than the card (4.10); the footer's room comes off the rows'. The Driving tab shows its header, the comparison and the footer until E.9.
- Game: `GarageSettings` (the spec's entries but the dump's, the key migration's and the marker's pin, E.10); `CardInput` (keys by `wasPressedThisFrame`, the pad by control name, the device used last from `GameInput.LastInputSource` and `ControlScheme`); `PadIcons` (`InputIcons` from the menu's `UIInputActionIcon`, else the loaded ones, five attempts 2 s apart); `CardControls` (ties them, writes `LastCompareCarId` at the menu's close and logs it each time, builds the hints); `CardSource` (the compared stock car, stock-vs-stock, the units). The load logs the controls line of 8.1.
- `tests/e2e/e8-compare.cmd`: the path of E.7 to the garage, the keyboard's hints, the comparison through the ring, the Driving tab, the comparison off and on, the close.
- `fix(codriver)`: a key answers one frame after its release (below, "Found").

#### Choices made here

- The marker's pin (`KeyCogMarker`, `CogMarkerPinned`, the pad's hold on the tab button) waits for E.10, with its hint: until then the tab button's hold does nothing.
- A compared bar shows its number only when it differs from the car's (6.11: "shown only when it differs"); its marker always shows.
- While comparing, the data value column is round(0.43 × 541) = 233 wide and the compared column starts round(fs) after it (4.7 reads either way).
- `CompareStockVsStock` got a description in the configuration file; the spec gives it none.

#### Found

- The key caps follow the keyboard's layout, as the spec says: on the developer's AZERTY keyboard the hints read "& / É Tabs · C Compare · ; / : Car" (Digit1 is "&", Comma ";", Period ":"). The e2e file checks the hints' labels, not the caps' characters. Whether this suits the players is R-17's to judge.
- OTH.CoDriver pressed a key twice: a `key` builds its state event from the keyboard's current state, and a `key` started on the frame the previous one's release was queued copied that key still down. In the game, comparison on, `key C` then `key Digit2` at once turned it off then on again (log: two "Card shows" lines, the second with the comparison and the Driving tab). The first run of `e8-compare.cmd` showed it as a rebuild without the comparison between the last `key C` and `key Escape`. Fixed test first (`AnswersAKeyOnTheTickAfterItsReleaseSoTheNextKeyWaitsAFrame` failed, then passed); after the fix the same two keys turned it off and switched the tab.
- The ring by id starts at BlastWagon, then Boar: on the car list, the first `Period` compares with Le Blast Wagon (632 B), the next with Le Boar (598 B), `Comma` back.

#### Verified (2026-12-20, 14:36 to 14:46, without the user)

- `uv run tools/game.py run tests/e2e/e8-compare.cmd` on the committed build (14:44): 42 replies, none failed; its five log lines, among them "Card shows Le Brick (stock) (Brick stock vs stock): PI 618 B, bars 57/58/66/68/39, compared with Le Blast Wagon PI 632 B, Driving tab" and "Compare car at the menu's close: 'BlastWagon', comparison on, already in the settings". Update cost in the menu 1068 frames, mean 0.069 ms, worst 38.768 ms. No window of the game on the user's desktop. Captures `e8-hints.png`, `e8-compare.png`, `e8-driving.png`: the blue comparison row, the markers and the compared column, the footer's hints; on the Driving tab the header, the comparison and the footer only.
- `e7-parts.cmd` passed again after the OTH.CoDriver fix (46 replies, none failed); the save after it differs from its zip by the time stamp, the area's time and weather only.
- F11: with `Units = Imperial` (a scratch run, the file set back to `Metric` after): Power "46 hp" / "80 hp", Torque "80 lb-ft", Weight "3527 lb", the tires in inches and cm in both systems (capture `e8-imperial.png`).
- F12 across a game start: `LastCompareCarId = Boar` set before a launch, the first `key C` compared with Le Boar; the close line read "'Boar', comparison on".
- The game's button icons were found at the first attempt (`InputIcons`).
- Tests: 287 OTH.GarageStatistics tests (33 new methods), 70 OTH.CoDriver tests. Each new method was seen failing: three batches of planted bugs for the controls (all 20 methods), three for the comparison and the footer (all 13); the CoDriver test before its fix.

#### Not verified

- The PlayStation set of the pad's hints (the user's pad is read as an Xbox one), and a button held while the card appears.
- A key or pad setting that names no control (the warning and the default): not run in the game.

### Session close (2026-12-20, E.8)

- Commits: `4f52d95` (controls core), `fcc086a` (comparison and footer core), `046ac7b` (OTH.CoDriver: a key answers a frame after its release), `987b09f` (E.8's game layer), `1b0a9f7` (the close line).
- The game's `BepInEx/plugins` holds the OTH.CoDriver of `046ac7b` and the OTH.GarageStatistics of `1b0a9f7`; its `oth.garagestatistics.cfg` has `LastCompareCarId = Boar`. The game is closed.
- Not done yet: the review of the branch's diff and `STATUS.md`, both at E.11.
- Next: the pad pass by the user, then E.9, the Driving tab and its schematic (F8).

### E.8 The pad pass (2026-12-20, the user)

- First pass, 14:58: nothing happened at the pad, though the log read "Card hints now for the pad (Xbox set)". Cause: the buttons were looked up with `TryGetChildControl` by the setting's name, and `selectButton` and `rightStickButton` are the `Gamepad`'s property names, not its layout's control names (`select`, `rightStickPress`): the lookup found nothing, so no button ever read pressed. Fixed: each setting name goes through its `Gamepad` property. No test level reaches it (a real pad in the game); the user's second pass is the verification.
- Second pass, 15:02, on the build of the fix (`5d821f9`): "tout est ok" (the user's word). The log shows the hints for the pad (Xbox set, the game's icons found), the View tap going through the 21 cars by id then off, the R3 tap switching to the Driving tab and back, the View hold turning the comparison off.

### E.9 The Driving tab and its schematic (2026-12-20)

A session that never saw the original's code, from the spec and the handoff of E.8.

#### Done

- Core: `DrivingModels` (spec 4.8, 6.9, 6.11): the tip-over rows, the gear chips (low range first, the preview's number and the compared car's for the same label), the heading's unit, the seven driving rows, the schematic's geometry, CoG height texts and weight split; `CardModels.Of` carries it in `CardModel.Driving`. `DrivingLayout`: the notice, the schematic, the headings, rows and chips wrapping across the inner width, the narrowed columns while comparing; the schematic's height comes off the room before the fitting scale (4.7's rule). `SchematicLayout`: the clamped geometry, body, cab, wheels, the CoG symbol and its preview at half opacity, the dashed drop, the height label kept above the ground, "F a% / R b%" and "FRONT →". `DrawnSprites`: the pixels of the four sprites (the body and the cab as signed-distance rounded rectangles, the cab open at the bottom; the wheel; the CoG symbol), anti-aliased by coverage.
- Game: `DrawnSpriteTextures` makes the sprites once per session (mipmapped textures, nine-sliced borders for the body and the cab, kept across scenes) and logs "Drawn sprites made"; `CardView` draws the shapes, and on a failure drops the schematic for the menu visit with the spec's warning.
- `tests/e2e/e9-driving.cmd`: the Driving tab on the car list, the comparison on and off, the engine preview on the live car with the tab kept.
- The footer tests of E.8 laid the footer under an empty Driving body; they now use an empty Performance body, and the test of the Driving tab checks the footer follows its last row.

#### Choices made here

- The dividers of the Driving body take 0.7 × gap above and below, as the Performance tab's (4.8 gives none).
- The schematic's top labels are round(1.2 fs) high; the spec gives their width only.
- A gear chip shows the compared speed whenever the compared car has that gear, even when it reads the same: 4.8 says "if it has one", and 6.11's "only when it differs" names data rows and bars.
- The drivetrain row takes its short form while comparing, as on the Performance tab.
- A preview moves the CoG symbol when the height differs by more than 1 µm; its label then reads "current → preview".

#### Verified (2026-12-20, 15:14 to 15:17, without the user)

- An exploration run (scratchpad) and `uv run tools/game.py run tests/e2e/e9-driving.cmd` (15:16, on the build of `692d5e4`'s source): 42 replies, none failed; its four log lines, among them "Drawn sprites made: Body 26 px, Cab 16 px, Wheel 64 px, Cog 64 px" and "Card shows Le Blast Wagon (BlastWagon live via local player, preview of Engine_stage_2): PI 842 S, …, Driving tab". Update cost in the menu 1130 frames, mean 0.095 ms, worst 40.742 ms. No window of the game on the user's desktop.
- Le Brick: CoG 46 cm, F 51% / R 49%, tip-over 56°/69°/68°, chips 1L 9, 2L 15, 1H 22, 2H 27, clearance 58 cm, 4x4 part-time + low range, both differentials locked, turning radius 3.7 m, winch 2.5 t · 10 m. Compared with Le Blast Wagon: "2H 27 · 22", "4x4 PT + low", the compared column. Le Blast Wagon live with the engine stage 2 highlighted: "2H 29 → 25".
- Captures `e9-driving.png`, `e9-compare.png`, `e9-preview.png`: the side view (rounded body, cab open at the bottom on the body, wheels, the CoG symbol with its dashed drop and height), the rows and chips inside the card's frame, the footer under them.
- Tests: 316 OTH.GarageStatistics tests (29 new methods). Each new method, and the reworked Driving test of E.8, was seen failing: four batches of planted bugs (model, schematic, layout, sprites), every method failing in at least one.

#### Not verified

- A preview that moves the CoG (a lift part): the exploration found the engine stages on the first row of the performance upgrades and a tool slot one row down; the other rows were not searched. Covered by the unit tests only.
- The warning when a sprite cannot be made: no game run makes Unity refuse a texture.
- The look of the schematic: accepted by the user as a first draft on the captures (2026-12-20), to revisit later if needed (R-17).

### Session close (2026-12-20, E.9)

- Commits: `7467479` (the Driving tab's core), `692d5e4` (its game layer and `tests/e2e/e9-driving.cmd`), `88c29e0` and `199a2b0` (this journal).
- The game's `BepInEx/plugins` holds the OTH.CoDriver of `046ac7b` and the OTH.GarageStatistics of `692d5e4`; its `oth.garagestatistics.cfg` has `Units = Metric`, `LastCompareCarId = BlastWagon`. The game is closed.
- Added to the roadmap on the user's word, on `main`, in v0.1.0: R-18, an OTH.CoDriver `pad` command, so the pad checks run without the user; done on this branch as E.10a, right after E.10.
- Two points stay open from E.9: a lift part's preview moving the CoG (E.10 needs one too, for the marker, spec 4.12) and the review of the diff (E.11, the whole branch).
- Next: E.10, the CoG marker (F9) and its pin remembered (F12), then E.10a.

### E.10 The CoG marker and its pin (2026-12-20)

A session that never saw the original's code, from the spec and the handoff of E.9.

#### Done

- Core: `CogMarkerLayout` (spec 4.12): when the marker is wanted, u, the icon on the projected CoG, the dashed line from the icon's edge to the ground, the tag's text, side and place around the card, the hiding behind the camera or off the screen, the ground's height and its two fallbacks; `CameraChoice` (the camera that draws the car). `CardControlState` holds the pin: `TogglePin`, taken from the settings at each menu opening, changing the marker only (no rebuild of the card).
- Game: `CogMarker` draws on an overlay canvas of its own (sorting order 32000, no raycaster), each frame from the live car's rigidbody, the ground from the wheel contacts every 0.5 s, the dashes made as needed and kept for the visit; a failure turns it off until the menu reopens, with the spec's warning; the camera warning of the spec when none is found. `GarageSettings` gains `KeyCogMarker` (B) and `CogMarkerPinned`; `CardInput` reads B and the tab button's hold; `CardControls` writes the pin at the menu's close with the compare car, logs "CoG marker pinned" / "unpinned", and adds "Pin CoG" to both footers (the pad's as "hold [tab button] Pin CoG", second, as 4.10 orders it). `CardView` gives the marker its body style, glyph fallback and screen rectangle; `LiveCarReader.ContactGroundY` is shared with the marker.
- `tests/e2e/e10-marker.cmd`: no marker on the car list, the marker on the live car's Driving tab, the lift's preview in the tag, hidden on the Performance tab until B pins it, the pin written, read at the next opening, taken off again.

#### Choices made here

- The garage shows a copy of the car, not the live car (below, "Found"): while `StateMerchantMenu.dummyChosenCarGameObject` is active, the marker takes the live car's CoG and ground in the live car's frame and draws them at the same place in the copy's frame, and picks the camera for the copy's layer. Without a copy it draws over the live car as the spec says. A departure from 4.12, which names the live car's `Rigidbody.worldCenterOfMass`: followed to the letter, the marker never shows in the garage.
- The line shows when the icon's center is more than 1.5 × 22 u from the ground point (4.12's "that distance"); "the ground is in front of the camera" takes the CoG's depth threshold, 0.01.
- The camera picked is kept while it stays usable; when it is lost, the search runs at most once a second.
- The tag writes the card's CoG height (the live car following its parts, 6.7), the same as the schematic's; the live car's height as read serves only the ground's fallback.
- `CogMarkerPinned` sits under "Remembered" with `LastCompareCarId` and got a description; the spec gives it none. The marker logs its camera with the candidates, its first showing of each visit, and once per visit where the CoG projects when it hides: the proof it ran, and what E.10 needed to find the copy.

#### Found

- In the garage (the lobby's `F`), the car on screen is `Car_BlastWagon_Dummy(Clone)`, on layer 16, with a rigidbody and no `VPVehicleController`; the live car `Car_BlastWagon(Clone)` is on layer 7 about 500 m away. `Main Camera` (mask `0x2010020`) sees layer 16, not 7; the only other camera, `Trax Camera`, is unusable. Drawn from the live car, the CoG projected behind the camera (depth −264). The copy's wheel hubs sit at the live wheels' local positions (±0.85, 0.41, 1.77 and −1.54), so the two frames match; the live CoG is at (0, 0.60, 0.12), the `CoM` transform.
- The performance upgrades, one `DownArrow` each: Moteur, Emplacement d'outil, Suspension, Résistance à l'eau, Pneus, Treuil, Protection. "Suspension Stage 2" (`SuspensionLift_stage_2`) is two rows below the engine; with stage 3 mounted, its preview lowers the CoG, 75 → 69 cm, and the clearance 78 → 72 cm (6.6: the raise against the mounted lift). This closes E.9's open point on a preview that moves the CoG: the schematic's symbol moves and reads "75 cm → 69 cm" (capture `e10-lift.png`).
- The marker over the copy, seen from the garage's camera at the front left, falls near the front-left wheel on screen: the car's center and that wheel project to almost the same column (computed 0.138 and 0.149 of the depth).

#### Verified (2026-12-20, 15:37 to 15:47, without the user)

- Three exploration runs (scratchpad) found the copy, then `uv run tools/desktop_observer.py uv run tools/game.py run tests/e2e/e10-marker.cmd` (15:44, on the source of `d1515a2`): 62 replies, none failed, its seven log lines, among them "CoG marker shows over the garage's copy 'Car_BlastWagon_Dummy(Clone)' through camera 'Main Camera': tag on the left, 10 dash(es) to the ground from the wheels, 'Center of gravity · 75 cm'" and "Compare car at the menu's close: 'BlastWagon', comparison off, CoG marker pinned, written to the settings". Observer: no window of the game or of Steam took the foreground. Update cost in the menu 1387 frames, mean 0.108 ms, worst 41.024 ms (E.9: 0.095 and 40.742).
- Captures `e10-marker.png`, `e10-lift.png`, `e10-pinned.png`: the symbol with its dashed line to the floor and its tag on the left of it (the right one would cover the card), "75 cm → 69 cm" with the preview in yellow, the marker on the Performance tab once pinned; the footer reads "B Pin CoG".
- F12 across a game start: `CogMarkerPinned = true` set before a launch, the marker showed at once on the Performance tab of the live car; B took it off and the close wrote `false` back.
- Tests: 353 OTH.GarageStatistics tests (22 new methods). Each was seen failing: five batches of planted bugs in `CogMarkerLayout` and `CardControlState`, every method failing in at least one. The core's commit `c2ef4d1` passes the check alone.

#### Not verified

- The pad's hold on the tab button (pin) and its hint: E.10a, with the virtual pad.
- The marker drawn over the live car itself, with no copy: no garage without one was met.
- The two warnings (no camera, the marker failing): no run makes them happen.
- The marker's look: the user's to judge on the captures.
- Multiplayer: as for the rest of the card, a session with the friend.

### Session close (2026-12-20, E.10)

- Commits: `c2ef4d1` (the marker's core), `d1515a2` (its game layer, the pin and `tests/e2e/e10-marker.cmd`), and this journal.
- The game's `BepInEx/plugins` holds the OTH.CoDriver of `046ac7b` and the OTH.GarageStatistics of `d1515a2`; its `oth.garagestatistics.cfg` has `Units = Metric`, `LastCompareCarId = BlastWagon`, `CogMarkerPinned = false`. The game is closed.
- Next: E.10a (R-18), OTH.CoDriver's `pad` command, then the pad checks of E.8 and E.10 without the user.

### E.10a The virtual pad (2026-12-20)

A session that never saw the original's code; OTH.CoDriver is our own code.

#### Plan (validated by the user, 2026-12-20)

- Goal: the pad checks of E.8 and E.10 (the pad's hints, View and R3 taps and holds, the pad's footer) run without the user, and the PlayStation set of hints, open since E.8, is seen.
- Approach: OTH.CoDriver gets `pad <button> [seconds]` and `pad device <xbox|playstation>`. The first `pad` press adds an Xbox pad unless a `pad device` came first. The device is added with the Input System's non-generic `InputSystem.AddDevice(layout, name, variants)` (`XInputControllerWindows` or `DualShock4GamepadHID`), made current before each press, and its buttons are pressed and released with the state events of `key` (ADR-014), held 0.1 s or the seconds given. Buttons are named as `Gamepad`'s properties (`rightStickButton`, `selectButton`), as OTH.GarageStatistics's settings name them. A new ADR-017 amends ADR-013 and ADR-014.
- Test levels: unit tests of the runner (the hold, the release, the answer a tick after it, the default pad, the family names, the refusals); end-to-end, `tests/e2e/e10a-pad.cmd` on the Xbox pad and its PlayStation run.
- Risks: the game may react to a new device (a "controller connected" screen, a pairing that does not take the virtual pad, a device disabled in the background); the DualShock layout's hat switch for the D-pad; the first run shows it.

#### Done

- `2713b34` takes the state event code out of `KeyPress` into `InputStateWriter`, with no change of behavior, so `key` and `pad` write their controls the same way.
- Core: `Runner` gets `pad <button> [seconds]` and `pad device <xbox|playstation>`; the press, the release after the hold and the answer one tick later are one path for keys and pad buttons (`StartPress`). `PadFamily` maps a family to its layout. Game: `PadPress` adds the virtual pad (`CoDriverPad`), makes it current before each press, refuses a button it does not know, a disabled pad or a removed one. ADR-017.
- `tests/e2e/e10a-pad.cmd`: the pad's hints and footer, R3 taps between the tabs, View taps through the compare cars, the View hold turning the comparison off, R3 holds pinning and unpinning the CoG marker on the live car's Performance tab, then the PlayStation pad and its hints.

#### Verified (2026-12-20, 15:59 to 16:01, without the user)

- First run: the pad worked; the file failed on its own `wait until ... CogMarker.active false`, the marker not being made yet on the Performance tab (`exists: false`). Changed to `exists false`.
- `uv run tools/desktop_observer.py uv run tools/game.py run tests/e2e/e10a-pad.cmd` (16:00, on this source): 56 replies, none failed, the six log lines: "Card hints now for the pad (Xbox set)", "Card hints: the game's button icons found ('InputIcons') at attempt 1", "CoG marker pinned", "CoG marker unpinned", "Card hints now for the pad (PlayStation set)", "Compare car at the menu's close: 'Boar', comparison off, CoG marker not pinned, written to the settings". `pad device` answered `XInputControllerWindows` then `DualShock4GamepadHID` as the device's type. The View taps showed "vs Le Blast Wagon (stock)" then "vs Le Boar (stock)". Observer: no foreground change, no window of the game on the user's desktop.
- Captures `e10a-xbox-hints.png` and `e10a-playstation-hints.png`: the footer reads "[R] Switch tab · hold [R] Pin CoG · [View] Compare · hold [View] Off" with the game's Xbox icons, then the same with the PlayStation icons (R3, and a finger for Share), the CoG marker drawn over the car on the Driving tab.
- This closes E.8's open point on the PlayStation hints and E.10's on the pad's hold and its hint.
- Tests: 83 OTH.CoDriver tests (5 new methods, 8 new refusal cases). Seen failing: the five methods before the runner's code (unknown command), then planted bugs in `Runner` and `PadFamily` (a hold of 0 accepted, a third word accepted, `pad device` read as a button, a number check skipped, an unknown family accepted, a case-sensitive family, the pad added at each press, no release, the hold ignored): each method and each refusal case failed in at least one batch.
- The run wrote `LastCompareCarId = Boar` to the settings; set back to `BlastWagon` by hand after it.

#### Not verified

- The game's own hints (Équiper, Retour) stayed in the Xbox set with the PlayStation pad: the game's behavior, not the card's; noted in ADR-017.
- A button held while the card appears (spec 4.11, ignored until released): no file holds a button across the menu's opening yet.
- The Share icon of the PlayStation set (a finger) is the game's sprite for that control: the user accepted it on the capture ("ok pour l'icône playstation", 2026-12-20).

### Session close (2026-12-20, E.10a)

- Commits: `2713b34` (the extraction), `79262d5` (the virtual pad, ADR-017, `tests/e2e/e10a-pad.cmd`), `6462fea` (this step's journal).
- The game's `BepInEx/plugins` holds the OTH.CoDriver of `79262d5` and the OTH.GarageStatistics of `d1515a2`; its `oth.garagestatistics.cfg` has `LastCompareCarId = BlastWagon`, `CogMarkerPinned = false`. The game is closed.
- Next: E.11.

### E.11 Docs, review and PR (2026-12-20)

A session that never saw the original's code, from the handoff of E.10a.

#### Done

- The branch rebased on `main` without a conflict (51 commits); the check passed on it. The commit hashes this journal cites from E.1 to E.10a are those from before this rebase: the commits keep their subjects.
- README: OTH.GarageStatistics's section, with the credit to OTHCarStats (KoZi, MIT, Nexus page 95), its controls, settings and log lines; the build section says what ADR-012 changed, and that OTH.CoDriver is never shipped.
- `CLAUDE.md`: OTH.GarageStatistics's architecture with the classes of E.7 to E.10, its hot path with the marker and E.10's measure, the end-to-end level with the virtual pad, the keyboard-only gotcha replaced (ADR-017).
- `STATUS.md` rewritten; the roadmap's R-7, R-16 and R-18 ticked; the inventory's OTHCarStats row names its rework.
- The `codriver-game-command-files` skill: the `pad` commands and a South press that confirms in menus (ADR-017), a failed command ending its file (ADR-016), a committed save key only behind guards that put the save back. Its text starts from the main checkout's uncommitted copy, where an automatic skill update had already added the `pad` commands and items 13 to 16; this branch commits that copy with the corrections, so the ADRs it cites land with it.

#### Decided with the user

- The CoG marker's look and E.10's departure from the spec, the marker drawn over the garage's copy of the car (captures `e10-marker.png`, `e10-lift.png`, `e10-pinned.png`): accepted (2026-12-20).
- OTHCarStats's page asks to be asked before a fork. OTH.GarageStatistics is no fork: its code is written here from end to end, from a spec of the original's behavior (ADR-010), so no request is made (the user's word, 2026-12-20). The README credits the original.

#### Review

Three agents without this session's context read the branch's diff (`git diff origin/main...HEAD`, 128 files) with the rules: OTH.GarageStatistics's core against the spec, its game layer, and OTH.CoDriver with the tools and the docs.

Fixed, each with a test where a level reaches it:

- OTH.CoDriver took `key 2` for Enter and `key Space,Enter` for Tab (`Enum.TryParse` reads numbers and flag sums), so a file meaning `Digit2` would have pressed a key that writes the save. A key or pad button is now a word (`RefusesAWrongArgument`: `key 2`, `key Space,Enter`, `pad 1` failed, then passed).
- `tools/game.py run` sent `quit`, then a kill after 60 s, to a game it had not started: the user's own, when it ran. It now leaves it alone; and a run ended by Ctrl+C or an error stops the game it started (`try`/`finally`), whose process ending also ends the wait. `launch` removes command files an interrupted run left in the inbox, which the next game would have run first; `backup` refuses while the game runs. `codriver.py` and `game.py` print in UTF-8 whatever the console's code page ("FRONT →"). No level reaches the tools (no Python tests, below); the two runs below went through the new `run`.
- `ModGuard`: an exception while taking the card down escaped to the game's call (`KeepsTheGamesCallSafeWhenTakingTheCardDownFailsToo` failed, then passed). The menu's close now destroys the card and the marker before writing the settings, and a failed save logs the spec's warning once (5) instead of turning the mod off with the marker's overlay left on screen. A card half built when its creation throws is destroyed. A body font size that is not a number lays the card out at 18 with a warning (`ClampsTheBodySize`: NaN and infinity failed, then passed).
- The CoG marker is drawn in `LateUpdate`, after the game's cameras moved, as spec 8.2 says; `Update` and `LateUpdate` are timed together. Its camera is picked again when the car's layer changes (the garage's copy, then the live car). The frame no longer allocates a closure each frame.
- E.6's claim that `OnDefocus` is declared on `StateUIPoppableState` only is wrong: `StateMerchantMenu` overrides it, so the patch runs for the menu only. The comment and the `nameof` say so.
- `tools/codriver.py`'s usage named a file that does not exist; the skill's exit code 2 also covers a game that ended.

Verified in the game after the fixes (16:23 to 16:26, on the build of these commits, without the user): `uv run tools/desktop_observer.py uv run tools/game.py run tests/e2e/e10-marker.cmd`, 60 replies, none failed, its seven log lines, the marker on capture `e10-pinned.png` as before; `tests/e2e/e10a-pad.cmd`, 56 replies, none failed. Both clean for the observer. Update cost in the menu, both methods: 1380 frames, mean 0.120 ms, worst 50.4 ms. `LastCompareCarId` set back to `BlastWagon` after the pad run.

A light review of those fix commits, by a fourth agent, found two more, fixed: a change of the car's layer waited for the camera search's one-second throttle, so the marker could hide for up to a second, and is now searched at once; an interrupted `run` waited for `quit` behind the file's last commands, where a second Ctrl+C left the game up, and now kills it at once. The close forgets the visit in a `finally`. `tests/e2e/e10-marker.cmd` passed again on that build (16:28, 60 replies, clean; mean 0.122 ms, worst 49.4 ms). No level reaches these but the game's run: the tools and the game layer have no unit tests.

Left as they are, with the reason:

- After a failed settings save, which warns once, a later close reads the values BepInEx kept in memory and logs "already in the settings": a log line only.

- The value column while comparing keeps 0.43 of the width and the compared column starts round(fs) after it: E.8 chose that reading of 4.7, which reads either way.
- A mass or range ratio of 0 gives a bar of 100 next to a "—" text: the spec's rule followed to the letter, met by no car of the game.
- `UpdateCost` exists in both mods, the GarageStatistics copy untested: the same code as OTH.CoDriver's tested one; it is shared at a third use.
- `CardLayoutTests.BuildsTheModelOfACar` checks bars over an empty scale: the bars' wiring is covered by the preview and comparison tests.
- The Python tools have no unit tests: their logic (the backup's rotation, the expected log lines) is small and runs at each e2e run. Proposed as a roadmap line.
- The backup keeps the 10 newest zips, so a save damaged without notice is gone after ten runs: each committed file that writes the save puts it back (ADR-016's guards), and its run is followed by a compare. Proposed with the line above.
- An empty catalog warns at each rebuild; drawn textures made before a failure are not destroyed; a failed car read is always worded as its prefab: none happens in the game today.
- `Mailbox.Take` can throw if the inbox disappears between two calls; the next frame recovers. ADR-013 says `quit` acts at the next frame, the code after the frame's replies: ADRs are not rewritten, and the journal of E.5a gives the code's order.

#### Not verified, carried to R-9

Each needs the user's verdict before the release (the process rule), closed by a play, a roadmap line, or accepted:

- Multiplayer: the card reads the local player's car only; never played with the friend.
- OTH.GarageStatistics, not reached by any save or run of this machine: a purchase's refresh and which optional hook fired (E.7); the "configured" and "live as read" fallbacks, an owned car configured from performance parts off the live car, the "effect unknown" notice (E.7); the damage line (E.6); a popup over the menu, the `PeekState()` back-off, the guard switching the mod off in the game, the plain panel fallback, the cost line outside the menu (E.6); a key or pad setting naming no control (E.8); a button held while the card appears (E.8, E.10a); the sprite and marker warnings, the marker over a live car with no garage copy (E.9, E.10).
- The schematic is accepted as a first draft (R-17).
- OTH.CoDriver and `tools/game.py` (development only): `key` on a disabled keyboard, the kill branch of `stop` (E.5a); R-16's open points (its journal).

### Session close (2026-12-20, E.11)

- Merged into `main` by rebase as PR #6, CI green: `814e0f4` (the docs), `25aa464`, `eb542fc`, `dc627d2` (the review's fixes), `e06ffd4` (the review in this journal), `2dafd92`, `d20b63c` (the fixes of the light review), `d6b6867`. On `main` after it: `5ce317e`, R-19 and R-20.
- The game's `BepInEx/plugins` holds both mods built from `2dafd92`'s source; `oth.garagestatistics.cfg` has `LastCompareCarId = BlastWagon`, `CogMarkerPinned = false`. The game is closed. The worktree and its branch are removed.
- Next: R-9, the first release; before it, the user's verdict on each "Not verified, carried to R-9" point above, multiplayer first.
