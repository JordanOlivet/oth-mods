# ADR-009 — The pack ships a third-party mod only when its license and its author's page both allow it, and links to the others

**Date**: 2026-12-19 · **Status**: accepted

The pack (R-9) is shared with a friend and may be published (ADR-001, ADR-004). The inventory (`docs/inventory.md`, R-4) found that most installed mods have no license, and that every Nexus Mods page of them forbids an upload to other sites. Two mods ship an MIT license while their Nexus page asks for permission before an upload, a change or a fork. The user decided how the pack treats them on 2026-12-19.

## Decision

- The pack holds the mods of this repository, and a third-party file only when its license allows redistribution and its author's page does not forbid it. BepInEx (LGPL-2.1) and MelonBridge's files (MIT) meet both.
- Every other mod the pack needs is installed from its author's page: the pack's instructions give the link and the version tested, and the inventory records them.
- When a license and the author's page disagree, the stricter one is followed until the author answers. An MIT license in a mod's archive or repository makes a fork lawful, but the fork waits for the author's answer when the page asks for permission (ADR-004 already asks the author first).

## Rejected alternatives

- Shipping every mod the two players run in one archive: the simplest install, but it re-uploads files whose authors forbid it.
- Leaving the decision to R-9: the inventory needs it now, to say what is done about each mod.
