---
name: oth-mod-settings-files
description: Use when reading OTH mod .cfg or MelonPreferences settings.
category: mod-config
---

# OTH mod settings files

Read a mod's settings from the files the game writes, not from its code: the files give the real key names, defaults, comments and the internal keys a menu must hide.

- BepInEx mods keep one file each in the BepInEx config folder (`oth.core.cfg`, `oth.garagestatistics.cfg`). MelonLoader mods share `UserData/MelonPreferences.cfg`, under a section named after the mod.
- The `#` line above a key is its only description. Limits and choices live in that text ("1024, 2048, 4096 or 8192", "Calm, Normal, Wild", "From 0 to 16"): parse them with care, or declare them.
- `SettingsVersion`, `KeysVersion` and `ConfigVersion` are internal: never show them.
- A key name is a Unity Input System name, `+` joins a combination ("Shift+F2"), and an empty value means off.
- Settings that only apply at startup say so in their comment; check that wording before promising a live change.
- To see what a settings panel wrote, read the key in the file it writes: the expect-log names the path. Better Shadows' `BetterShadows/SunShadowResolution` is in `UserData/MelonPreferences.cfg`, and OTH.PebbleMultiplier's `General/Multiplier` is in `BepInEx/config/oth.pebblemultiplier.cfg`.
