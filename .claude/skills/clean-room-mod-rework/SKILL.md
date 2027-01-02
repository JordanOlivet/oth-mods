---
name: clean-room-mod-rework
description: Use when reworking a BepInEx mod clean-room from a spec.
category: mod-rework
---

# Clean-room mod rework

Rework an abandoned mod from its observed behavior: a reading session writes a spec with no line of code, and a session that never saw the original writes the mod from that spec alone.

0. Before any reading: check what the game already does for the same effect. Read the game's own update announcements and the interop member names of the features the mod adds. Scope the rework to what the game still lacks, and keep the rest out of the spec. Only then start item 1. A rework that redoes the game's own work is ruled out, and the user decides the scope with this check in hand.
1. Reading session: decompile the original DLL in the scratchpad only. Write `docs/specs/NAME.md` with the behavior, the settings, the formulas and the game members the mod touches. The spec holds no code and no decompiled snippet.
   Before the spec is committed, the main session checks it itself, not on the reading agent's word: grep the spec for code-like patterns (`=>`, statement-ending `;`, `if (`, `var `, `new X`, braces alone on a line, fenced blocks), then list the scratchpad to confirm the decompiled tree is gone. Commit the spec alone, after the check passes.
2. The user reads the spec and signs it off before anything is implemented. Then challenge its design with them (features, interface, mechanics: kept, changed, dropped or added), and offer a grilling: a rework improves on the original, it does not copy it (ADR-018). Record the outcome in the journal; it wins over the spec.
3. Implementing session: work from the spec and that outcome only. Do not open the decompiled code or the scratchpad.
4. The original DLL and decompiled code never enter the repository.
5. Rework even when the original is MIT: some authors' pages ask permission before a fork.
6. Each rework has its own name. Its README credits the original as its inspiration, with a link.
7. The spec covers the whole mod. The first release ships the features the players use, tested in the game; the rest follows in later releases, each tested.
8. Each rework is a native BepInEx plugin, released on its own GitHub release.
9. Where the spec leaves a point open or contradicts itself, the implementing session makes one choice, writes it under "Choices made here" in the journal, and lists it in the final report under "Écarts à la spec (à valider)". The user validates those before the release; the spec is not edited to fit the code.

ADR-010 holds this rule; it superseded ADR-004's "its code is never read". Source: journal 2026-12-19-direction.
