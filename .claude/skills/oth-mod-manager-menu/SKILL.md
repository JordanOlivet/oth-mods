---
name: oth-mod-manager-menu
description: Use when touching OTH Mod Manager's MODS menu or OTH.Core.
category: game-modding
---

# OTH Mod Manager menu and achievements

The multiplier's row on the MODS page is drawn only through `OthCoreMenu` (ADR-007). Nothing else in the plugin references OTH.Core.

- Compile against `stubs/OTH.Core`, never the real DLL; the game's `OTH.Core.dll` loads at run time. Stub rules: `verify-external-contract-first`.
- Register from `Plugin.Load`, only when the chainloader has `com.oth.core`; a failure logs a warning that names the config file, and the file still sets the multiplier.
- The row writes the config entry, so a change applies at once (ADR-006). A value outside the row's list shows "Custom".
- The mod's ON/OFF switch is read once at `Load` (`Mods.IsEnabled`): it applies at the next start, so testing it needs a restart.
- Do not call `Advantage.MarkUsed`: the user chose to let Steam achievements trigger normally (2026-12-04). Do not reopen this without the user.
- An ADR amended by a new one: the index line gets "amended by NNN", the old ADR file is not rewritten.
- Check: `uv run tools/check.py`; the in-game check is the user's, handed over with `playtest-handoff`.
