# ADR-010 — Rework a third-party mod in a clean room: a spec read from its code, an implementation that never saw it

**Date**: 2026-12-19 · **Status**: accepted · **Supersedes**: ADR-004

ADR-004 rewrote a mod from its behavior alone and asked its author first. The user wants a mod reworked as soon as it bothers the two players, without waiting for its author and without licenses stopping it. Behavior seen from outside misses what a rework needs: the formulas, the settings and their ranges, the game members hooked. The repository is public, so it must still hold only code written here (journal 2026-12-19-direction).

## Decision

- A third-party mod is reworked as soon as it bothers the players, broken or missing, without waiting for its author and without telling them.
- The rework goes through a clean room, with two separate agents:
  - A reading agent decompiles the original DLL, or reads its source, in the scratchpad, and writes `docs/specs/<mod>.md`: its behavior, its settings with their defaults and ranges, its formulas, its texts on screen, the game members it touches and when. The spec holds no line of the original's code, and no paraphrase of it statement by statement.
  - The user reads the spec before any code.
  - A session that never saw the original code writes the rework from the spec alone. It never opens the decompiled files, the original's source or the reading agent's transcript.
- Decompiled code never enters the repository, and is deleted from the scratchpad once the spec is written.
- A mod is reworked even when an MIT source exists (ModConfigurator up to 0.7.2, Salochi Core): their Nexus pages ask permission before a fork.
- A rework has a name of its own and credits the original mod as its inspiration in its README section, with a link to its page.
- The spec covers the whole mod. The first release of a rework holds the features the players use, tested in the game; the rest comes in later releases, each tested.
- The game members a mod touches are facts, not expression: the missing members tool lists them from its DLL (ADR-008), and a rework may hook the same members.

## Rejected alternatives

- ADR-004's rewrite from behavior alone, after asking the author: slow, it waits on authors who stopped answering, and it misses the formulas and hook points a faithful rework needs.
- One agent that reads the original and writes the rework: its code would be a derived work of the original, which a public repository cannot hold.
- Forking an MIT source: their pages ask permission first, and a fork carries code the repository would rather rewrite in its own form.
- Patching the original DLLs (Mono.Cecil), as was done for Salochi Core on 2026-12-04: the result is the author's work. It stays a local stopgap.
