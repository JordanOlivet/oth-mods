# 2026-12-22 — R-6 ModConfigurator rework

The second clean-room rework (ADR-010). ModConfigurator 0.9.0 (Probastian, Nexus page 62) shows the mods' settings in the game's own; its Settings tab fails since the 2026-12-17 game update, on `ContextUISettingsMenu.get_InterfaceButton()`, gone.

## Decided with the user (2026-12-22)

- The rework is not a copy: once the spec is read and before any code, the interface, the features and the mechanics are challenged, in a grilling if the user wants one. It holds for every rework (ADR-018).
- D.1: it edits BepInEx's configuration entries, and MelonPreferences while MelonBridge runs the MelonLoader mods.
- D.2: OTH.GarageStatistics gets no reload of its file; a change made through the menu is checked in the game instead.
- D.3: OTH.PebbleMultiplier's row leaves OTH Mod Manager's page, and the `OTH.Core` stub goes with it; an ADR will supersede ADR-007 when the code does it.
- D.4: the rework's name is OTH.ModSettings.

## Design (ADR-018), settled with the user in a grilling on 2026-12-22

Where it differs from the spec, this section wins.

Role and access:

- The one menu for every mod's settings, designed for and tested on the two players' mods; other mods work through their standard declarations, with no promise.
- It opens in the main menu and in play, the game visible behind it. Two ways in: a "Mods" button in the game's settings, and a keyboard key that can be changed. No pad shortcut.
- Everything can be done with a pad, except typing. While the menu is open the car's controls are blocked; the game is not paused.

Panel:

- A panel of our own in the game's style, not a transformed game page. Two columns on the left of the screen: the mods, then the chosen mod's settings in a scrolling list, the description below.
- Every loaded mod is listed, those without settings too, with version and author; BepInEx's own settings are not. Disabled mods stay in the list, greyed.
- It opens again on the last mod and setting. Internal settings are never shown; test and detail settings are folded under "Advanced".

Values:

- Numbers: a slider when the bounds are known, round steps with a pad, the value typed at the keyboard; without bounds, arrows and typing. Texts with known choices get a list.
- A change applies at once. Each setting changed since the menu opened can go back to its value from before.
- Reset to default: per setting without confirmation; for the whole mod, keys left out, with confirmation; a separate action resets the mod's keys.
- A mark on the settings known to need a restart, from the descriptions first, then as we find them.

Keys:

- A "Keys" view in our list gathers every mod's keys; nothing is added to the game's Controls page.
- A key used twice (by the game or another mod) is accepted with a warning that names the other use.
- A combination (Shift+F2) is always shown as it is, and can be set only where the mod is known to understand one.

Mods on and off:

- A switch per mod, applied at the next start. None for OTH.ModSettings nor MelonBridge; a warning when a loaded mod depends on the one turned off.

What describes a setting:

- An API without a reference: a mod attaches tags to its BepInEx entries, which the menu reads by name, so the mod runs the same without the menu. It holds a description only: names, texts per language, choices, bounds, key or button, advanced, hidden, restart. OTH.PebbleMultiplier and OTH.GarageStatistics use it. No action button, live value or linked setting until a mod needs one.
- For a mod that does not use it, a file of ours shipped with the menu completes its declarations: bounds, choices, names, settings to hide. It never holds a third-party mod's description, which is read from the mod at run time: their pages ask before reuse.
- French or English for the menu and our mods, after the game's language (English for any other); the others' mods stay in English.

Delivery:

- v0.2.0: all of the above. v0.2.1: search, favorites, and a view of the settings that differ from their default. Sharing settings between the two players: not scheduled.
- The original ModConfigurator is disabled on the players' machines; OTH Mod Manager's menu (F7) and Winters' (Shift+F10) stay, unused.

Assumed, listed to the user and accepted:

- The opening key is chosen once the keys already taken are checked.
- When a mod and our file disagree, the mod wins.
- Resetting a mod's keys asks for a confirmation too.
- OTH.PebbleMultiplier and OTH.GarageStatistics get a new version with their tags and French texts.

Before the implementation plan, a throwaway mod tries three points in the game: a panel of ours driven with a pad, the car's controls blocked, a loaded DLL renamed.

## Steps

1. The spec, `docs/specs/ModConfigurator.md`, by a reading agent; the orchestrating session reads the spec only.
2. The user reads it, the design is challenged (ADR-018), then an implementation plan is validated.
3. The code, by a session that never saw the original, in a worktree.
4. The tests in the game, the review, the PR, then the release v0.2.0.

## Found

- OTH.GarageStatistics reads its entries at each use (`GarageSettings`), so a change of an entry in memory should apply at once; only a hand edit of its file waits for the next start. Read in the code, not verified in the game.
- MelonPreferences still holds the settings of seven active mods: Better Shadows, Dynamic Weather, Fast Travel, Wet World, Elevation, Improved Engine Sounds, Performance Fixes.
- The spec is written (2026-12-22, 11 features). The orchestrating session read the spec and the agent's report only, scanned the spec for code-like text and private details (none), and checked that the decompiled folder is gone. The spec comes from the code and the interop; nothing in it was observed in the game.
- `ContextUISettingsMenu.InterfaceButton` served only to place the "Mods" button last, and `AccessibilityButton` likely took its place; but the original's page is the game's HUD page transformed, and that page gained an odometer row: repairing the button alone would leave it among the mods' settings (spec 15).

## Trial in the game (2026-12-22)

A throwaway mod (a canvas of ours with 19 buttons and a slider in a clipped list, outside the repository), driven by OTH.CoDriver's keyboard and virtual Xbox pad in the invisible game; the readings are its log lines and captures.

- A panel of ours works with a pad, in the main menu, over the game's settings menu and in play. It pushes the game's own UI input map (`GameInput.PushMap(GameInput.Map.UI)`, taken back with `PopMap` and the returned id); the game's event system then moves between plain Unity selectables with explicit navigation, repeats while a direction is held, submits, and moves the slider. The list scrolls by following the selected row. In play the event system has no selection nor input module before the push and works after it.
- The car's controls are blocked by that same push. The driving map is off while the panel is open: full throttle on the pad left the throttle action at 0 and the speed at 0.00 m/s, against 4.85 m/s with the panel closed. Opened while driving with the throttle just released, the car went from 3.68 to 0.13 m/s within the next half-second reading: the game brakes it by itself. Popping the map gives the controls back. The game is not paused (time scale 1).
- Over the settings menu, the pad's B closed our panel and the game's menu together. With `StateUIPoppableState.CanPop` set to false on the state below while the panel is open, and restored 0.3 s after it closes, B closes the panel alone and the next B the menu.
- A loaded DLL can be renamed while the game runs: `OTH.PebbleMultiplier.dll` and the trial's own in `BepInEx/plugins`, `Elevation.dll` in `Mods`, each renamed to `*_disabled` and put back.
- The font must be chosen: the first font found was the handwritten one of the main menu's polaroids, another one in play.
- To reach play from the lobby with the virtual pad: `buttonSouth` opens the map on a cabin, `buttonSouth` again spawns the car there, then `wait until 40 topState StateGame`. It writes to the save (`Player1.json`): the save was put back from its backup, compared byte by byte.
- Not verified: the mouse on the panel, a real pad, a PlayStation pad, typing a value, the panel over the pause menu, multiplayer, whether a game prompt left on screen behind the panel ("A: go to camp") reacts to the pad's A, a start with a DLL renamed by a mod.
- The original's failure was seen in that run's log: opening the settings menu logs `MissingMethodException` on `ContextUISettingsMenu.get_InterfaceButton()`, so its button is most likely not added (the spec's section 18 left it open; no capture of the menu was taken).

## Implementation, E.1 to E.7 (2026-12-22)

The steps and what remains of each are in `docs/plans/r6-modsettings.md`. Commits: `9ee480d` plan and ADRs, `cb63209` test tools, `19fee67` core, `b0c2412` shared `UpdateCost`, `7077052` mods and settings read (E.4), `1780b31` panel (E.5), `2752f10` CoDriver's `mouse`, `8860d0a` editing (E.6), `e52589c` light under the mouse, `cdbccc6` Keys view (E.7), `a0db92f` conflicts told by screen, pad buttons compared, input kept.

Found:

- The game keeps its Universal and UI action maps on in the main menu, the lobby and the garage; the map screen adds MapNavigation and part of WheelNavigation. An enabled action therefore does not say that it does something on that screen: `KeyPlaceNames.OfGame` places the actions by map and name. The driving screen was not reached by that reading, so the placement of the driving maps comes from their names.
- `InputSystem.onEvent` takes a managed delegate through Il2CppInterop. An event marked `handled` never updates the device's state, so a mod that polls the keyboard sees nothing. The keyboard's text is another kind of event and still arrives.
- The report that says everything is up must go through, or the game would believe a key still held (`HeldControls`).
- Better Shadows' switch changes nothing readable in the main menu: it was a bad witness for the kept input. F7 is a good one: OTH Mod Manager opens its page and the panel closes.
- OTH.CoDriver cannot press the d-pad of a virtual PlayStation pad: the runs move with the Xbox one.

Verified on 2026-12-22, in the game driven by OTH.CoDriver, after `a0db92f`'s last code change: `r6-e5-panel.cmd`, `r6-e6-editing.cmd`, `r6-e7-keys.cmd`, `r6-e7-kept-input.cmd` pass; the check passes. The user accepted the look and said the editing works, mouse wheel included. `r6-e4-settings.cmd` last passed at `cdbccc6`, `r6-e5-play.cmd` at `1780b31`. The panel open costs 0.14 to 1.23 ms per frame on average, 70 ms at worst, when it opens.

E.8, mods on and off (2026-12-22), commits `0995f9f` game.py, `c423d36` the switch, `6763ee7` the dependencies turned on along. No ADR: the `_disabled` suffix is the one the players' folders already used, settled in the design above.

- MelonBridge loads the MelonLoader mods from memory, so a loaded mod does not know its file: `ModFiles` finds it by the assembly name each DLL of `Mods` holds.
- Cecil cannot read a `BepInDependency` with its flags unless it can open `BepInEx.Core`: OTH.PebbleMultiplier had no switch and the Tacoma was missing from the list (since E.4) until the reader got BepInEx's folder. Found by the first run in the game.
- A TextMeshPro label lower than its font's line, with the ellipsis overflow, draws nothing while its `text` reads right: the line of a mod whose change waits was blank, seen on a capture only.
- `tools/game.py run` gives the mods' DLLs their names back, and takes several files, one start of the game each; `--keep-settings`, which nothing used any more, is gone.
- Verified over three starts (`r6-e8-1-off.cmd`, `r6-e8-2-on.cmd`, `r6-e8-3-back.cmd`): Elevation and OTH.PebbleMultiplier turned off are not loaded by the next start, QuickShift turned on is, Elevation turned on again runs at the third; turning OTH Mod Manager off asks first when the 4Runner needs it; neither OTH.ModSettings nor MelonBridge has a switch. The DLLs were compared by name and hash before and after: only OTH.ModSettings, redeployed, differs. `r6-e4-settings.cmd`, `r6-e5-panel.cmd`, `r6-e6-editing.cmd`, `r6-e7-keys.cmd` and `r6-e7-kept-input.cmd` pass again. Bugs planted in the switch, the warning and the dependencies are all caught; each of the twelve new tests was seen failing.
- Turning on a mod whose dependency is off would make it fail at the next start (the user's word): the panel asks, then turns on what it needs first, through every level, then the mod; it stops at the first DLL it cannot rename. Seen in the game with OTH Mod Manager off and the 4Runner turned on (`r6-e8-1-off.cmd`).
- Not verified: a rename that fails, in the game. A dependency that is not installed at all is not reported: a MelonLoader mod's references do not tell a mod from a library.

E.9, the completing file's content (2026-12-22), commits `feat(mod-settings): stop a number at its only bound` and `feat(mod-settings): French names, bounds and steps for the installed mods`:

- Every shown setting of the other authors' mods has a French name, and its choices too; the mods' own descriptions stay in English (ADR-021). Improved Engine Sounds gives display names of its own, the other mods none: the file also gives English names where the identifier reads badly ("Dlss target fps", "Fog grid12px").
- A number can have one bound only (`Setting.limits`): before, a lower bound without an upper one was ignored, and the left arrow took a distance or a duration below 0. It has no bar. Bounds the wrong way round, in another author's tag, are ignored.
- Improved Engine Sounds describes no setting and gives no bound: its settings have steps only, and a lower bound for the two frequencies and the distortion.
- The log says "Every setting the completing file names for a loaded mod exists" when it is so.
- A name must make sense alone, since the Keys view shows it without its neighbours, and hold in about 36 characters: "Touches des mods dans les Commandes" was cut, seen on a capture.
- Over the Hill Unlimited 0.4.5, turned on for the run, disables itself in the current game: "Couldn't apply the player cap patches, so the mod is disabled. The game has probably been updated."
- Verified in the game, in French: `r6-e9-1-on.cmd` and `r6-e9-2-names.cmd` (eleven pages read, a distance stopped at 0), then `r6-e6-editing.cmd` and `r6-e7-keys.cmd` again; two key names changed after that, and `r6-e7-keys.cmd` passed once more. The DLLs were compared by name and hash before and after: only OTH.ModSettings, redeployed, differs. Four new tests, seen failing on seven planted bugs.
- Not verified: the names in an English game; the advanced settings' names unfolded, but for Dynamic Weather's; the effect in play of each step and of the lower bounds at 0.

E.10, our own mods, with R-23 (2026-12-22), the six commits from `feat(pebble-multiplier)!` to `fix(garage-statistics): keep the card on the highlighted car`:

- OTH.PebbleMultiplier no longer knows OTH Mod Manager (ADR-022): `OthCoreMenu`, `stubs/OTH.Core` and the menu's part of `PebbleMath` are gone. Its multiplier has a lower bound of 1 and no upper one, so no bar.
- OTH.GarageStatistics tags its fourteen entries; the two it writes itself (`Remembered`) are hidden. Its entry of the completing file keeps the author only. The French texts keep "Performance" and "Driving", the card's tabs, whose texts are in English.
- Only the plugins' `Name` changed. The mods' lines in BepInEx's log and the header of their settings files now carry the new name ("[Info :Mod Settings]"); the list's order changed, and the command files that press a line by its number with it.
- Found: with the card on screen, a change of the units in the panel showed only at the next move in the menu, since nothing marked the card out of date. `CardController.SettingChanged` does.
- A new unit test compares the fields of `build/ModSettingTag.cs` with what the panel reads: a field renamed on one side alone would be ignored in silence.
- The panel takes the event system's selection, so over the car selection the card went to the car driven while the panel was open. It now stays on the highlighted car (the user's word): `CardController` drops a lost highlight at the next frame only, and not while the selection is outside the menu. Cost in the mechanic menu, `e10-marker.cmd` before and after, back to back: mean 0.103 then 0.104 ms (1394 and 1388 frames), worst 40.1 then 39.7 ms; `e6-card.cmd` and `e8-compare.cmd` pass.
- `tools/game.py run` puts the settings back after its last file only: `e10a-pad.cmd`, run after `r6-e7-keys.cmd` in one call, failed because that file had moved the tab to another pad button. Run alone, it passes.
- Verified in the game, in French: `r6-e10-own-mods.cmd` (names, sections, the multiplier stopped at 1 and applied at once), `r6-e10-live.cmd` (the weight of the highlighted car goes from 1600 kg to 3527 lb with the panel open; without the first fix the units stay metric, without the second the card shows the car driven, 2800 kg), and again `r6-e4` to `r6-e9` but `r6-e5-play.cmd`, and `e10a-pad.cmd`. The tag's new test was seen failing on a renamed field.
- Not verified: the English names in an English game, a pebble gain with 0.2.0 in play, the hold time changed in the panel.

E.11, the docs and the review (2026-12-22):

- The branch was rebased on `main`: the hashes above are those of before the rebase, the commits' subjects are the same. Merged on 2026-12-23 by PR #8, from `df91131` to `3cf5323`: the review's fixes are `63a19a0`, the game's menu actions `ec9e23f`.
- The skill of OTH Mod Manager's menu is gone with `OthCoreMenu` (ADR-022). What it held that still binds: our mods do not call OTH.Core's `Advantage.MarkUsed`, so Steam achievements trigger normally (the user's word, 2026-12-04).
- `docs/INSTALL.md` still describes v0.1.0, the release one can download: it changes with v0.2.0.
- The review, by two agents without the author's context, found no blocker in the panel and six defects, fixed with a test where a unit test reaches: a bar moved by a press elsewhere, a tag of another author that kept the panel from opening, the input not given back after a pad unplugged or an error, a disabled copy that showed the running plugin's settings, a locked file never written again, two needed mods in one DLL. Its findings on the save tool are in the journal of R-20.
- Left as they are: a whole number above 2^53 typed in the panel is rounded, since every number goes through a `double` and no mod has such a setting.
- Found by the last point of E.5, `r6-e11-prompts.cmd`: in the lobby, the pad's A pressed in the panel opened the game's map behind it, since that screen listens to the same UI map the panel pushes. Turning the game's menu actions off at each frame was not enough: F9 being on the keyboard, the first press on the pad changes the input device, and the game enables its actions again during that press. With the hook of ADR-024 the file passes; it failed before it, twice. In play, the prompt "A: go to camp" shown at the cabin does not hear the panel's A either.
- A second review, of the fixes alone, found three more in the panel, fixed with a test: a locked file dropped when the panel closed at once, a tag's choice that is null or for a decimal, a step of 0.5 on a whole number; and a bar held by the mouse while the pad moves the selection, fixed by reading only.
- Verified in the game on 2026-12-22 with the last build: every `r6-*.cmd` and `e10a-pad.cmd` pass; `e7-parts.cmd` and `e9-driving.cmd` passed earlier the same evening, before the panel's last fixes, which do not touch OTH.GarageStatistics. The panel open costs 0.400 ms per frame on average in `r6-e5-panel.cmd`, 0.397 before those fixes.
- Not verified in the game: a pad unplugged while a value is typed, a save as the game quits with the panel open, a drag that starts beside a bar, the game changing screen by itself under the open panel (its menu actions could stay on where the new screen wants them off).

Not verified: a bar slid with the mouse, the mouse while driving, a real pad, the kept input with a pad, multiplayer.
