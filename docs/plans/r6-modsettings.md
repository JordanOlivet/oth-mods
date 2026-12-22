# R-6 OTH.ModSettings: implementation plan

Validated by the user on 2026-12-22. The design is in `docs/journal/2026-12-22-r6-modconfigurator.md` and wins over the spec, `docs/specs/ModConfigurator.md`; this plan says how it is built. States: `[ ]` todo, `[x]` verified, `[~]` what remains, `[-]` dropped with the reason.

## Goal

OTH.ModSettings 0.1.0, a panel in the game that sets every mod of the two players, with the keyboard, the mouse and a pad. OTH.PebbleMultiplier and OTH.GarageStatistics, in 0.2.0, describe their settings to it.

## Decisions (D.1 to D.4 are the journal's)

- D.5 The opening key is F9 alone, without a modifier: none of the game's default bindings names a function key (the binding paths of its `global-metadata.dat`), F7 is OTH Mod Manager's, F8 Upgrade Refund's, Shift+F9 Dynamic Weather's. It can be changed.
- D.6 The completing file is embedded in the DLL: one file to install; an addition needs a new version.
- D.7 The MelonLoader mods' entries are read by code compiled against a stub of MelonBridge's `MelonLoader.dll`, in `stubs/MelonLoader`, so MelonBridge stays optional.
- D.8 A key can be cleared only where the mod is known to understand an empty key.
- D.9 Winters' shared menu (`OTHMenu`) is an entry of its own, without a switch: several mods share it.
- D.10 F9 opens the panel while driving and in the menus, not while loading, in a cutscene or in the photo mode.

## Controls

| Where | Up / down | Right | Left | A / Enter | B / Escape |
|---|---|---|---|---|---|
| Mods list | previous / next mod | into its settings | nothing | into its settings | closes the panel |
| Settings list | previous / next setting | raises, or next choice | lowers, or previous choice | toggles, opens or confirms | back to the mods |

- The d-pad, the left stick and the arrow keys do the same; held, they repeat. The highlighted mod's settings show at once on the right.
- LB / RB, and Page Up / Page Down, go to the previous / next mod from the settings list only, and stay in the settings. In the mods list they do nothing (the user's word).
- X or Delete resets a setting to its default, Y or Backspace puts back its value from before the panel opened. In the mods list X or Delete resets the whole mod but its keys, after a confirmation.
- A or Enter on a number or a text starts typing at the keyboard; Enter or A keeps the value, Escape or B drops it.
- The mouse selects the setting under it, lights the mod under it, clicks a mod, an arrow, a value or a hint, slides a bar while held, and its wheel moves the selection.
- The Keys view, first in the mods list, gathers every mod's keys. A or Enter on a key waits for the next one pressed; Escape or B keeps the old one, Delete or X clears it where the mod understands no key. Each mod with several keys has a line that resets them, after a confirmation.
- The moves are blocked while a value is typed or a key captured.

## Steps

Each step is at least one commit that passes the check; the test level is after the dash.

- [x] E.1 This plan and the ADRs: the panel (019), the tags (020), the completing file (021), OTH Mod Manager's row leaves (022, supersedes 007).
- [x] E.2 The test tools: `tools/game.py` backs up the mods' settings; OTH.CoDriver gets `type <text>` - unit, then end-to-end.
- [x] E.3 The core: kinds of settings, bounds and steps, keys and conflicts, values from before, languages, the completing file - unit.
- [x] E.4 The mods and their settings read and written, from BepInEx and MelonLoader, saves grouped - end-to-end.
- [x] E.5 The panel, the "Mods" button, the opening key, the navigation. The user judges the look on captures before E.6 - end-to-end. The user accepted the look on 2026-12-22. A game prompt behind the panel against the pad's A: seen at E.11, the lobby's A opened the map behind the panel; fixed (ADR-024), `r6-e11-prompts.cmd`.
- [x] E.6 Sliders, lists, typing, the value from before, the resets - unit and end-to-end.
- [x] E.7 The Keys view: capture, combinations, clearing, conflict warnings - unit and end-to-end. Pad buttons are compared as well. A conflict is told from a use on another screen: a mod says where its key works (`Where`, ADR-020), the game's actions are placed by their map and name (`KeyPlaceNames.OfGame`), and what says nothing counts as everywhere. While a key is waited for or a value typed, `InputTap` keeps the keyboard's and the pads' events from the game and the other mods. Not seen: a key a mod fixes in its code (OTH Mod Manager's F7, Upgrade Refund's F8), which is no setting. Not verified: the kept input with a real pad.
- [x] E.8 Mods on and off by renaming their DLL, with the dependency warning - unit and end-to-end. "Mod enabled" is the first line of a mod's settings, the selection starts below it; the resets leave it alone. The warning counts the mods the next start runs, a declared hard dependency (BepInEx) or a referenced assembly (MelonLoader). Turning on a mod whose dependency is off asks, then turns both on (the user's word). Not seen in the game: a rename that fails.
- [x] E.9 The completing file's content for the installed mods, QuickShift and Over the Hill Unlimited included (the user's word) - unit for its form, end-to-end for its matching. Left out: Salochi's cars and fixes, Gunther's Performance Plus, OTHCarStats. A bound is given only where the mod's description says it or where it goes without saying (a distance starts at 0). No setting has the restart mark: no description of these mods asks for one.
- [x] E.10 The tags and French texts of OTH.PebbleMultiplier and OTH.GarageStatistics, both 0.2.0; `stubs/OTH.Core` and OTH.GarageStatistics' entry of the completing file (its pad buttons) removed. With it R-23: the display names lose their "OTH." prefix ("Garage Statistics", "Pebble Multiplier", "Mod Settings"); the plugin ids, the DLLs and the settings files keep theirs - unit and end-to-end. OTH.CoDriver, never shipped, keeps its name. `docs/INSTALL.md` still describes v0.1.0: it changes with the release.
- [x] E.11 Docs, review, PR, with R-20 in the same PR at the user's word. The release v0.2.0 waits on the user's word, and `docs/INSTALL.md` changes with it.

## Risks

- The other mods read the keyboard directly: their shortcuts can fire while a value is typed or a key captured.
- A game prompt left on screen behind the panel may react to the pad's A: it did in the lobby; fixed at E.11 (ADR-024).
- A conflict with the game names its action by its internal name, in English.
- A mod that reads its settings only at its start does not follow a change: it gets the restart mark once seen.

## Left to the user

The look, the mouse, a real pad, multiplayer.
