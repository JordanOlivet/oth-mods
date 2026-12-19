# 2026-12-19 — Inventory of the installed mods (R-4)

No plan: the change is documentation only, and touches no contract.

## Decided with the user

- The inventory records this machine's install only; the set both players run is the pack's (R-9).
- A mod with no license, or one that forbids redistribution, is not shipped in the pack: the pack links to its page (ADR-009).
- The Nexus Mods pages are read in Orca's built-in browser.

## Found

- A plain fetch of a Nexus Mods page gets HTTP 403; Orca's browser reads them without an account.
- The archives in the user's downloads are named `<name> <page number> <version> <date> <id>`: the number is the mod's Nexus Mods page, `https://www.nexusmods.com/overthehill/mods/<number>`. Eleven mods have their archive there; Improved Engine Sounds has a Nexus page but no archive left. The Salochi mods come from the Salochi Launcher (GitHub releases); Over the Hill Unlimited's DLL was built from the commit of its GitHub release 0.4.5.
- The names in the DLLs do not always match the pages: Wet World, Better Shadows, Dynamic Weather and Fast Travel say "Johnathan", their pages "Winters" (uploaded by JWinterss); QuickShift says "Spencer", its page LaValle00; Upgrade Refund's author field is the template's "you".
- Two installed mods are third-party updates of someone else's mod: Upgrade Refund (NyanCat6666's update of panlat's, made by disassembling the DLL) and the disabled Gunther's Plus (GoblinSlayerMods' AI update of Juke45's).
- The game folder's `LICENSE` (MIT, KoZi) and `CHANGELOG.md` are OTHCarStats'; `changelog.txt` is BepInEx be.788's.
- Most Nexus pages use the same permissions: no upload to other sites, permission needed to modify, ask before a fork. Winters' four pages instead ask to be asked before reuse or re-upload, and to credit SquidFromWish as well; Salochi's three ask for a link rather than a re-upload.
- Three licenses disagree with their pages: OTHCarStats' archive carries an MIT `LICENSE` (no public source found), ModConfigurator's repository is MIT up to 0.7.2 (0.9.0's source is not public), and Over the Hill Unlimited's repository is MIT, while their Nexus pages forbid an upload elsewhere and ask permission before a change or a fork. ADR-009 follows the stricter until the author answers.
- No broken mod was updated on Nexus since the 2026-12-17 game update: the latest page update is 2026-11-30.
- Salochi's issue oth-cars#1 is still open, with no comment.
- `BepInEx/config/com.bepis.bepinex.configurationmanager.cfg` is left from a trial of BepInEx's Configuration Manager, whose DLL is not installed.

## Done

- `docs/inventory.md`: loaders, then each mod with its file, its name, version and author from its DLL's attributes, its source, its permissions quoted from its page or license, its state after the update, and what is done about it.
- ADR-009, the pack's rule for third-party mods.
- Status and roadmap.

## Verified

- Each DLL's `[MelonInfo]`, `[BepInPlugin]` and assembly attributes read with a Mono.Cecil script in the scratchpad (metadata only, ADR-004); each archive listed with `tar -t`, and only its text files read.
- The 19 Nexus pages read in Orca's browser on 2026-12-19: 100, 95, 62, 84, 96, 89, 68, 127, 154, 169, 168, 131, 123, 143, 140, 137, 39, 9 (and 117, an unrelated hit of the search).
- Licenses of the GitHub repositories with `gh api repos/<owner>/<repo>`; the commits the installed DLLs were built from (their `AssemblyInformationalVersion`) looked up in those repositories.
- `dotnet run --project tools/MissingMembers -c Release -- "<game folder>"`, 2026-12-19 20:41, exit code 1: the same breaks as the journal 2026-12-19-missing-members-tool, and `Mods/UpgradeRefund.dll: nothing missing`, with `not checked: Type.GetMethod(StateMerchantMenu, ?) in UpgradeRefund.RefundMod.Call`.
- `uv run tools/check.py`: 7 steps passed, 27 unit tests in `OTH.PebbleMultiplier.Tests` and 34 in `MissingMembers.Tests`, on each commit of the branch.
- An agent without this session's context reviewed the branch: see "Review".

## Not verified

- The state of the mods that load is static: none was played since the update (unchanged from STATUS.md).
- Improved Engine Sounds' download is gone from the downloads; its page (131) is found by its name and author, not by an archive.

## Review

Fixed: Over the Hill Unlimited is a third mod whose license and page disagree (ADR-009, this journal, status); ADR-009 said every page forbids an upload, Winters' and Salochi's do not; Salochi's pages ask for a link rather than a re-upload, now quoted; MelonBridge's repository is private, said where the inventory and ADR-009 cite it; the Upgrade Refund call not checked now has its run above; ADR-004 is marked amended by 009; the status named one of OTHCarStats' two missing members; MelonLoader's version, QuickShift's `README.txt` and Over the Hill Unlimited's `.pdb` added.

A second review, of the fix commit alone, found four wording points, fixed in the next commit.

Left: the author field "Johnathan" stays beside the pseudonym Winters. It is what the public DLLs declare, and the bootstrap journal already cites it.
