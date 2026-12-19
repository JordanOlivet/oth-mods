# ADR-009 — One GitHub release per rework, no pack

**Date**: 2026-12-19 · **Status**: accepted · **Amends**: ADR-001 (its pack shipped with one version)

ADR-001 shipped the mods together as one pack. The user does not want a modpack: the repository is a public workspace to rework the Over the Hill mods nobody maintains, and the friend still needs a simple way to install what it builds (journal 2026-12-19-direction).

## Decision

- No pack. The repository gives what it builds, and nothing else: the third-party mods the players still use stay with their authors.
- Each rework ends with a GitHub release of the repository, tagged `v<major>.<minor>.<patch>`: v0.1.0 brings the test mod's base (kept out of the release, ADR-011) and the OTHCarStats rework, then one release per rework, in the roadmap's order.
- A release carries the DLLs of the mods built here that a player installs, and an install note: BepInEx's version, where each DLL goes, and a link to each third-party mod the players still use, at the version known to work.
- Each mod keeps its own version, shown in its load line; the release notes give it.
- ADR-001's other points hold: one repository, one project per mod, each a native BepInEx plugin, the tools that find what a game update broke beside them.

## Rejected alternatives

- One archive holding every installed mod, ours and third-party (ADR-001's pack): it redistributes mods whose licenses do not allow it, and makes the repository a modpack, which the user does not want.
- One release per mod, each with its own tag: a game update that breaks several mods means several releases, and the friend has to assemble them; one release of the repository gives the set that was tested together.
