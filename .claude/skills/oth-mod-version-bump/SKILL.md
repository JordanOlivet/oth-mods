---
name: oth-mod-version-bump
description: Use when bumping an OTH mod's version for a release.
category: release
---

# Bump an OTH mod's version everywhere it is written

A version bump is one commit that changes every place the old version is written. Find them with `git grep -n -e '0.2.0' -- . ':!docs/journal'` over tracked files, never from memory, and grep again after the edit: the old string must be gone from the mod's files.

Places to check for each mod:

1. The `Version` element of the mod's `.csproj`.
2. The `Version` constant in the mod's `Game/Plugin.cs`.
3. The `# expect-log:` lines of `tests/e2e/*.cmd` that name the version, such as `Garage Statistics 0.2.0 loaded in game`.
4. The install example and the release notes in `README.md` and `docs/INSTALL.md`.
5. The mod's row, version column, in `docs/inventory.md`.

Then, in the same commit:

- If the release also removed a setting or a panel row, follow the codriver skill's item 27: replace fixed-count `key DownArrow` presses in `tests/e2e/` with waits on the row's text.
- Rebuild the DLL and read the load line in a real run's `BepInEx/LogOutput.log`. The new version must appear there before the bump is reported as verified.
