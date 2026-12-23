# ADR-026 — The favorites are one hidden entry of the menu's own configuration file

**Date**: 2026-12-23 · **Status**: accepted

R-21 lets the player mark settings of any mod as favorites. The marks must outlive the session, a mod turned off, and an update of either mod.

## Decision

- They are one text entry, `Favorites` in section `General` of `BepInEx/config/oth.modsettings.cfg`, hidden from the panel by its own tag.
- Each favorite is written `mod/section/key`: the mod's id in the panel (a BepInEx GUID, or a MelonLoader mod's name), then the entry's category and key as its loader declares them. They are separated by semicolons; `%` and `;` inside a name are written `%25` and `%3B`.
- A favorite that names no setting of this start is kept and not shown: its mod may be off for a while.
- Settings only: a mod is one line of a list the panel already shows.

## Rejected alternatives

- A file of our own next to the configuration: one more file to write, to back up and to explain, for one line of text.
- A mark in each mod's own configuration file: those files are the mods', and MelonLoader's holds only what a mod declared.
- Identifying a favorite by its shown name: it changes with the game's language and with our completing file.
