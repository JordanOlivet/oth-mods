# ADR-006 — Apply a change of the multiplier while the game runs, by watching the configuration file

**Date**: 2026-12-04 · **Status**: accepted · **Amends**: ADR-005 (the multiplier was read at game start)

## Decision

- The plugin watches `BepInEx/config/oth.pebblemultiplier.cfg` with a `FileSystemWatcher` and calls `ConfigFile.Reload()` when the file is written, created or renamed. BepInEx 6 reads the file only at start.
- The multiplier follows the entry's `SettingChanged` event, which `Reload()` raises only for a value that changed (read in BepInEx be.788: `SetSerializedValue` sets `BoxedValue`, whose setter compares). An in-game configuration menu raises the same event, so it would work with no more code.
- It also follows `ConfigReloaded`, raised after every reload. In be.788 a changed value is first stored in the entry, then the file is saved (`SaveOnConfigSet`), then `SettingChanged` is raised: a save that fails (the editor holds the file) ends in BepInEx's catch, the event is lost, and later reloads see no change. Re-reading the entry after each reload closes that gap; the handler does nothing when the value is the same.
- The save inside the reload rewrites the file under the user's editor, with BepInEx's own layout. It is kept: an in-game menu needs it to persist its changes, and with one entry nothing is lost.
- The patch reads the multiplier at each gain through a volatile field: the watcher's events run on a thread pool thread.
- A value below 1 is replaced by 1 with a warning, at start and at each change; the rule is `PebbleMath.EffectiveMultiplier`.
- Every exception of a reload is caught and logged as a warning: one escaping the watcher's thread pool thread would end the game. A file still locked by the editor is the usual case; the change then applies at the next save. A failure of the watcher itself is logged as an error.

## Rejected alternatives

- Requiring BepInEx ConfigurationManager (an in-game menu): one more plugin to install for one number. It stays usable, since it raises `SettingChanged`.
- Reading the file at each gain: a disk read in the game's call for nothing, almost always.
- A polling timer: the watcher does the same without a thread waking up for nothing.
