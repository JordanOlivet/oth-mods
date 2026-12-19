# 2026-12-19 — The project's direction, after the inventory (R-4)

The inventory of the installed mods (branch `docs/r4-inventory`, pull request 3) was built on the pack of ADR-001 and R-9: it proposed ADR-009, a pack shipping only what licenses allow. The user then said the repository is not meant as a modpack but as a workspace to rework the mods nobody maintains, and that licenses must not stop a rewrite. A grilling with the user settled the direction below; pull request 3 was closed, its branch kept for its facts (commits `7615923`, `815c653`, `4913345`, `65531fa`).

## Decided with the user

Purpose:

- The repository is a workspace to rework the Over the Hill mods nobody maintains, not a pack. It is public on GitHub.
- A mod is reworked as soon as it bothers the two players (broken or missing), without waiting for its author and without telling them.
- The friend gets our mods from a GitHub release: the DLLs built here, and an install note linking the third-party mods still in use. One release per rework: v0.1.0 holds the test mod and the OTHCarStats rework.

How a mod is reworked:

- Clean room, with two separate agents. A reading agent decompiles the original DLL in the scratchpad and writes `docs/specs/<mod>.md`: behavior, settings, formulas, game members touched, and no line of code. The user reads the spec. Then a session that never saw the original code writes the mod from the spec alone. Decompiled code never enters the repository. This replaces ADR-004's "never read its code".
- A rework is written even when an MIT source exists (ModConfigurator up to 0.7.2, Salochi Core): their Nexus pages ask permission before a fork.
- A rework has a name of its own and credits the original as its inspiration in its README, with the link.
- The spec covers the whole mod. The first release of a rework holds the features the players use, tested in the game; the rest follows in later releases, each tested.

Platform and tests:

- Every rework is a native BepInEx plugin (ADR-001 holds). MelonBridge stays in its own repository: it is not limited to Over the Hill. Once the reworks are done, oth-mods no longer depends on it.
- A test mod in this repository, after the user's Rehearsal (Minecraft): it drives the game from scripts, reads its state, takes captures, measures, so a rework iterates without a manual play test each time; the user still plays a control pass from time to time. Its base (command channel, state, capture) comes with the first rework; it grows with what each rework needs.
- Its channel is files, as Rehearsal: commands in `inbox/*.cmd`, one JSON line per command in `outbox.jsonl` (chosen by Claude at the user's request: a protocol the user's skills already drive, scriptable from bash or Python, nothing listening on the network in a multiplayer game, a readable trace of each test).

Order:

- OTHCarStats first: read-only and documented in detail, so the clean room and the test mod are broken in on a simple case. Then ModConfigurator, Wet World, Performance Fixes.
- The ModConfigurator rework edits BepInEx's configuration entries, and MelonPreferences while MelonLoader mods still run through MelonBridge.
- OTH.PebbleMultiplier's menu moves from Salochi Core's MODS page (ADR-007) to the ModConfigurator rework. Salochi Core is reworked only if it becomes useful again (its cars, R-10); R-14 waits.
- R-4 stays: a lighter inventory in a new pull request, from the closed branch's facts: per mod, its source, author, version, state, whether a rework is planned, and its license in one line.

## Assumed by Claude, not asked

- OTH.PebbleMultiplier keeps its row on Salochi Core's page until the ModConfigurator rework exists.
- The documents to change: ADR-001 amended (a GitHub release per rework instead of a pack), ADR-004 superseded by a clean-room ADR, an ADR for the test mod and its file channel, the README and `CLAUDE.md` ("What this is" and the README's first lines speak of a pack), and the roadmap (R-9 and the "Pack v0.1.0" section replaced by sections per release).
- The test mod's name and each rework's name are chosen when its subject starts.

## Found

- Every installed MelonLoader mod has a Nexus Mods page; the number in the name of its archive in the downloads is the page's. A plain fetch of a page gets HTTP 403; Orca's built-in browser reads them without an account. The facts per mod are in `docs/inventory.md` and `docs/journal/2026-12-19-inventory.md` on branch `docs/r4-inventory`.
- MelonBridge's repository is private; the user will make it public after a check for private details, in MelonBridge's own roadmap.
