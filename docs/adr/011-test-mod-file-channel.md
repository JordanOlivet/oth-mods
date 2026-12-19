# ADR-011 — A test mod of our own drives the game from command files

**Date**: 2026-12-19 · **Status**: accepted

A rework is checked in the game: the IL2CPP runtime cannot run outside it, so the integration level is absent and the end-to-end level was a manual play test. A play test for every change of a rework is slow, and its result is a recollection, not a trace. The user's Rehearsal does this for Minecraft: a mod that drives the game from scripts, reads its state, takes captures and measures (journal 2026-12-19-direction).

## Decision

- A test mod, a native BepInEx plugin, lives in this repository beside the reworks. Its name is chosen when the OTHCarStats rework starts.
- Its channel is files, as Rehearsal's: command files in an `inbox/` folder, one command per line, read in name order and deleted once read; a file is written under another name first, then renamed to `.cmd`, so a half-written file is never read; `#` starts a comment line. Every command gets one JSON line in `outbox.jsonl`: `file`, `line`, `cmd`, `ok`, then its own fields. Captures go to `shots/`. The folder's place under the game is chosen with the base.
- Its base comes with the first rework (R-7): the command channel, a `state` command and a capture. It then grows with what each rework needs to be checked: the state it reads, the actions it plays.
- A rework's checks are scripts that write commands and read `outbox.jsonl`. The user still plays a control pass from time to time, and every release is tested in the game.
- It is a development tool: a release does not ship it to players.

## Rejected alternatives

- A network channel (a socket, HTTP): a port listening inside a multiplayer game, and a client to write; files are scriptable from bash or Python, already driven by the user's skills, and leave a readable trace of each test.
- A test mod in its own repository: it grows with each rework, so it is versioned with them; Rehearsal itself is Minecraft's and cannot be reused.
- A manual play test for each change: slow, and it leaves no trace to compare.
