# ADR-004 — Apply a change of the multiplier while the game runs, by watching the configuration file

**Date**: 2026-12-04 · **Status**: accepted · **Amends**: ADR-003 (the multiplier was read at game start)

## Decision

- The plugin watches `BepInEx/config/oth.pebblemultiplier.cfg` with a `FileSystemWatcher` and calls `ConfigFile.Reload()` when the file is written, created or renamed. BepInEx 6 reads the file only at start.
- The multiplier follows the entry's `SettingChanged` event, which `Reload()` raises only for a value that changed (read in BepInEx be.788: `SetSerializedValue` sets `BoxedValue`, whose setter compares). An in-game configuration menu raises the same event, so it would work with no more code.
- The patch reads the multiplier at each gain through a volatile field: the watcher's events run on a thread pool thread.
- A value below 1 is replaced by 1 with a warning, at start and at each change; the rule is `PebbleMath.EffectiveMultiplier`.
- A file still locked by the editor fails the read: the plugin logs a warning, and the change applies at the next save.

## Rejected alternatives

- Requiring BepInEx ConfigurationManager (an in-game menu): one more plugin to install for one number. It stays usable, since it raises `SettingChanged`.
- Reading the file at each gain: a disk read in the game's call for nothing, almost always.
- A polling timer: the watcher does the same without a thread waking up for nothing.
