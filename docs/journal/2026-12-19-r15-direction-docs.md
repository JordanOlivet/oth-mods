# 2026-12-19 — R-15 The docs of the new direction

The source is journal 2026-12-19-direction: every decision below comes from it. Docs only, no plan needed.

## Done

- ADR-009, one GitHub release per rework, amends ADR-001: no pack; a release carries the DLLs built here a player installs and an install note linking the third-party mods still used; each mod keeps its own version.
- ADR-010, the clean room, supersedes ADR-004: a reading agent writes `docs/specs/<mod>.md` from the decompiled DLL or the source, the user reads it, a session that never saw the code implements; reworks even over an MIT source; own name and credit, no notice to the author; the spec covers the whole mod, the first release holds what the players use.
- ADR-011, the test mod: in this repository, Rehearsal's file channel, its details copied from Rehearsal's README, "The inbox" (`inbox/*.cmd` written then renamed, read in name order and deleted, `#` comments, `outbox.jsonl` with `file`, `line`, `cmd`, `ok`, `shots/`); its base with R-7, grown per rework.
- R-14 waits on R-10: Salochi Core is reworked only if its cars come back. R-6 also covers MelonPreferences while MelonBridge runs MelonLoader mods.
- The ADR index: 001 "amended by 009", 004 "superseded by 010". ADR-007 keeps its status: its move to the ModConfigurator rework happens in R-6.
- `CLAUDE.md`: "What this is", the end-to-end level from R-7, `docs/specs/` in the architecture, the clean-room gotcha. README: the first lines no longer speak of a pack.
- The roadmap: sections per release, v0.1.0 (R-15, R-4, R-7 OTHCarStats with the test mod's base, R-9 the first release), v0.2.0 (R-6 ModConfigurator), v0.3.0 (R-5 Wet World), v0.4.0 (R-8 Performance Fixes); "Restore" became "Rework"; R-14 waits on R-10.

## Assumed by Claude, to confirm with the user

- R-9 is kept rather than dropped: it becomes the first release, with the install note and the repository made public; the later releases close their rework's subject.
- The test mod is not shipped in a release (ADR-011): a development tool the friend does not need.
- The repository is private until the first release, then public (`CLAUDE.md`): the direction says public, the timing is Claude's.
- The tag is repository-wide (`v0.1.0`), and each mod keeps its own version in its load line (ADR-009).
- ADR-010's reading agent may read a source instead of decompiling (the MIT ones), and its rejection of a fork adds a second reason: a fork carries code the repository would rather rewrite in its own form.
- ADR-010 asks to delete the decompiled files from the scratchpad once the spec is written, and forbids the implementing session the reading agent's transcript.

## Verified

- `uv run tools/check.py`: 7 steps passed, after the review's fixes.
- A light review by an agent without this session's context found four small points, all fixed: ADR-009's wording on the test mod, the assumptions above, the comment of `tests/MissingMembers.Tests` still citing ADR-004, two roadmap lines too long. ADR-008 still cites ADR-004: an ADR is never rewritten, the index marks 004 superseded.

## Not verified

- Nothing to run in the game: docs and one comment only.
