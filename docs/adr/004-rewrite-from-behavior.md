# ADR-004 — Rewrite a third-party mod from its behavior, never from its code

**Date**: 2026-12-19 · **Status**: accepted

Most of the installed mods come with no license, or one that does not allow redistribution. The pack is shared with a friend and may be published, so it must hold only code the user has the right to share.

## Decision

- A broken third-party mod is first checked for a license and a public source (the inventory, `docs/inventory.md`). The author is asked before any rewrite: an update or a license can make it unnecessary.
- A mod whose license allows it can be forked: its license and its authors' credit come with it, and the inventory says so.
- Otherwise the mod is rewritten from its behavior: what its README, its settings and the game show it does. That description, written down first in the subject's journal, is the specification.
- The game members a mod touches are facts, not expression: a tool may list them from its DLL to find what a game update broke, and a rewrite may hook the same members. Its code is never read to be copied, translated or paraphrased, and no decompiled code of a mod enters the repository.
- A rewrite gets a name of its own and credits the original mod as its inspiration in the README.

## Rejected alternatives

- Patching the original DLLs (Mono.Cecil), as was done for Salochi Core on 2026-12-04: quick, but the result is the author's work and cannot be shared without their license. It stays a local stopgap.
- Decompiling a mod and fixing its code: the same problem, and a decompiled copy is a derived work.
