# 2026-12-04 — Change the multiplier while the game runs (R-3 of the old repository, see 2026-12-19-pebble-multiplier-move)

## Plan

- Goal: a save of `oth.pebblemultiplier.cfg` changes the multiplier at once, while the game runs.
- Approach: a `FileSystemWatcher` calls `ConfigFile.Reload()`; the plugin follows the entry's change; the patch reads the multiplier at each gain. The behavior of `Reload()` in BepInEx be.788 is read first, by decompiling it.
- Test level: unit for the "below 1 means 1" rule, moved into `PebbleMath`; end-to-end by hand in the game for the reload, since the integration level is absent.
- Risks: the watcher's events run on a thread pool thread, where an escaping exception ends the game.

## Found

- BepInEx 6 reads a plugin's configuration file only at start. `ConfigFile.Reload()` (be.788, decompiled with ilspycmd) reads the file under its I/O lock and calls `SetSerializedValue` on each known entry; that sets `BoxedValue`, whose setter raises `SettingChanged` only when the value differs. With `SaveOnConfigSet`, the change also saves the file, which raises one more watcher event; that reload finds no change and stops there.
- A value that does not parse is ignored by BepInEx with its own warning, and the previous value stays.
- CA1001 refused a `Plugin` holding a disposable watcher in an instance field: the watcher is held in a static field instead, one per game process, like the Harmony patch.

## Done

- `ConfigWatcher`: a `FileSystemWatcher` on the configuration file that calls `Reload()` on a write, a creation or a rename; an `IOException` (file still locked) logs a warning.
- `Plugin` follows the entry's `SettingChanged` and logs `Multiplier changed: x2 -> x3`; `MoneyPatch.Multiplier` is a volatile field read at each gain.
- `PebbleMath.EffectiveMultiplier`, the "below 1 means 1" rule, moved from `Plugin` into the core with its test.
- ADR-006, README, `CLAUDE.md`, status.
- After the review (an agent without this session's context): the reload catches every exception, not only `IOException` (an `UnauthorizedAccessException` while an editor replaces the file would have escaped the thread pool thread and ended the game); the watcher's `Error` event is logged; the plugin also follows `ConfigReloaded`, because in be.788 the file is saved before `SettingChanged` is raised, and a failed save loses the event while the entry already holds the new value.

## Verified

- Unit tests: 13 passed. `UsesOneForAMultiplierBelowOne` was seen failing with `EffectiveMultiplier` first written as `=> configured` (the cases 0 and -3 failed).

- In the game, played by the user with the build of `ced59f8`: `Multiplier = 2` changed to 3 and saved while the game ran. `LogOutput.log` shows, in order: `Cannot reload ...oth.pebblemultiplier.cfg, the multiplier stays as it was until the next save: The process cannot access the file ... because it is being used by another process.` (the editor still held the file: the review's first fix caught it), then `Multiplier changed: x2 -> x3` (a later event of the same save), then `Pebbles +15 x3 = +45`.
- One launch before that froze after the click on Solo: Windows logged "Application Hang" at 02:21:38. OTH Mod Manager's debug log placed the main thread in the game's own code, the plugin's configuration file had not been written since the start, and the plugin logged no reload. The next launch loaded the save. Freezes of 8 s at start and at exit appear in earlier sessions too.

## Not verified

- The second review fix (a save that fails inside the reload, losing `SettingChanged`): no level reaches it (the tests never load BepInEx, the integration level is absent), and it was not reproduced in the game. Verified by reading be.788's `ConfigFile` and `ConfigEntry<T>`.
- The cause of the freeze on Solo: not found; nothing points to the plugin.
