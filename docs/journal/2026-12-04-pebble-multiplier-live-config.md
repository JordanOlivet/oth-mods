# 2026-12-04 — Change the multiplier while the game runs (R-3)

## Found

- BepInEx 6 reads a plugin's configuration file only at start. `ConfigFile.Reload()` (be.788, decompiled with ilspycmd) reads the file under its I/O lock and calls `SetSerializedValue` on each known entry; that sets `BoxedValue`, whose setter raises `SettingChanged` only when the value differs. With `SaveOnConfigSet`, the change also saves the file, which raises one more watcher event; that reload finds no change and stops there.
- A value that does not parse is ignored by BepInEx with its own warning, and the previous value stays.
- CA1001 refused a `Plugin` holding a disposable watcher in an instance field: the watcher is held in a static field instead, one per game process, like the Harmony patch.

## Done

- `ConfigWatcher`: a `FileSystemWatcher` on the configuration file that calls `Reload()` on a write, a creation or a rename; an `IOException` (file still locked) logs a warning.
- `Plugin` follows the entry's `SettingChanged` and logs `Multiplier changed: x2 -> x3`; `MoneyPatch.Multiplier` is a volatile field read at each gain.
- `PebbleMath.EffectiveMultiplier`, the "below 1 means 1" rule, moved from `Plugin` into the core with its test.
- ADR-004, README, `CLAUDE.md`, status.

## Verified

- Unit tests: 13 passed. `UsesOneForAMultiplierBelowOne` was seen failing with `EffectiveMultiplier` first written as `=> configured` (the cases 0 and -3 failed).

## Not verified

- The change in the game: waits for the user's test.
