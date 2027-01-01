# ADR-027 — BepInEx be.794 on every system, and the mods are built against it

**Date**: 2027-01-01 · **Status**: accepted · **Amends**: ADR-002 (its BepInEx build, be.788)

ADR-002 builds the mods against be.788, the build installed in the game folder then. The game's native Linux version crashes on be.788, with or without a mod, and runs on be.794 (journal 2027-01-01-r30-steam-deck-trial). The launcher (R-30) installs BepInEx, so it has to know which build goes where. On Windows, every mod we ship, the test mod, MelonBridge and the MelonLoader mods it runs behave on be.794 as on be.788 (journal 2027-01-01-r30-5-bepinex-794-windows).

## Decision

- One BepInEx build for every system: 6.0.0-be.794 (commit 54792c7), in its Windows zip for Windows and Proton, in its Linux zip for the native version.
- The mods build against `BepInEx.Unity.IL2CPP` 6.0.0-be.794, compile-time only, from the same feeds.
- The build changes again only after the same trial: the command files of `tests/e2e/` run on the new build, with the mods installed. A file that fails there is run on the old build before the new one is blamed.

## Consequences

- A player on be.788 installs be.794 over it with the release that says so, by extracting the zip over the game folder; BepInEx generates its interop again at the next start.
- The mods built against be.794 still load and run on be.788 on Windows, seen on 2027-01-01: a player who updates the mods alone is not stopped. It is not the set we test, and nothing keeps it true.

## Rejected alternatives

- be.788 on Windows and be.794 on Linux: two builds to test at each change, for no gain measured on Windows.
- Waiting for a stable BepInEx 6: there is none yet, only pre-releases and the bleeding edge builds.
