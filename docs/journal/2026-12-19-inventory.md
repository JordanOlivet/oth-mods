# 2026-12-19 — R-4 Inventory of the installed mods

No plan: documentation only. A first inventory, built for the pack of ADR-001, went to pull request 3 with an ADR on what the pack could ship; the direction of the same day (journal 2026-12-19-direction) dropped the pack, and pull request 3 was closed. Its branch, `docs/r4-inventory` (commits `7615923`, `815c653`, `4913345`, `65531fa`), keeps the long version: each mod's file, its permissions quoted from its page, and the review of those facts. This lighter one is built from it.

## Decided with the user

- Per mod: its source, author, version, state, whether a rework is planned, and its license in one line (journal 2026-12-19-direction).
- This machine's install only; what the friend installs is each release's install note (ADR-009).
- The Nexus Mods pages are read in Orca's built-in browser.

## Found, on the first branch

- A plain fetch of a Nexus Mods page gets HTTP 403; Orca's browser reads them without an account.
- The archives in the user's downloads are named `<name> <page number> <version> <date> <id>`: the number is the mod's Nexus Mods page. Improved Engine Sounds has a page but no archive left. The Salochi mods come from the Salochi Launcher (GitHub releases); Over the Hill Unlimited's DLL was built from the commit of its GitHub release 0.4.5.
- The names in the DLLs do not always match the pages: Winters' four mods say "Johnathan", QuickShift "Spencer", Upgrade Refund the template's "you".
- Two installed mods are third-party updates of someone else's: Upgrade Refund (NyanCat6666's update of panlat's, by disassembling the DLL) and the disabled Gunther's Plus (GoblinSlayerMods' AI update of Juke45's).
- The game folder's `LICENSE` (MIT, KoZi) and `CHANGELOG.md` are OTHCarStats'; `changelog.txt` is BepInEx be.788's.
- Most pages forbid an upload elsewhere, ask permission to modify and ask before a fork. Winters' four ask to be asked before reuse or re-upload, and to credit SquidFromWish too; Salochi's three ask for a link rather than a re-upload. OTHCarStats, ModConfigurator (up to 0.7.2) and Over the Hill Unlimited carry an MIT license their pages contradict. Under ADR-010 a rework does not depend on it.
- No broken mod was updated on Nexus since the 2026-12-17 game update: the latest page update is 2026-11-30.

## Done

- `docs/inventory.md`: the loaders, one table row per mod (version, author, source with its link, state, rework, license in one line), and notes on what a rework or a release needs (the authors to credit, Salochi Core's local patch).
- Roadmap and status.

## Verified

- On the first branch, 2026-12-19: each DLL's attributes read as metadata with Mono.Cecil; the 19 Nexus pages read in Orca's browser; the GitHub licenses with `gh api`; the missing members tool run at 20:41, exit code 1, with the breaks of journal 2026-12-19-missing-members-tool. Two reviews checked those facts.
- This file copies them: no fact was gathered again.
- `uv run tools/check.py`: 7 steps passed, before and after the review's fixes.

## Not verified

- The state of the mods that load is static: none was played since the update.
- Improved Engine Sounds' page (131) is found by its name and author, not by an archive.

## Review

An agent without this session's context checked every fact against the first branch's inventory: all match. Fixed: page 137 is the Salochi Launcher's, and "Salochi" is the GitHub owner, not a page's name; Salochi Core's credit to OverTheHillPlus (legomaster188) is back; the disabled mods say "to settle (R-10)" rather than a rework; Upgrade Refund points to R-11; the check's result is recorded here.
