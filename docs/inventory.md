# Inventory of the installed mods

What is installed in the game folder of this machine, where each mod comes from, what its author allows, how it stands after the last game update, and what this repository does about it (R-4). The friend's install is not recorded: the set both players run is the pack's (R-9).

- **As of** 2026-12-19, game updated on 2026-12-17.
- **State** comes from the missing members tool (`dotnet run --project tools/MissingMembers -c Release -- "<game folder>"`, ADR-008) and from `BepInEx/LogOutput.log`. "Nothing missing" is static only: no mod was played since the update.
- **Name, version and author** come from each DLL's `[MelonInfo]` or `[BepInPlugin]` attribute, read as metadata (ADR-004).
- **Source** is the archive in the user's downloads, whose name carries the Nexus Mods page number (`OTH.WetWorld 100 0.31.2 …` is page 100), and the page itself, `https://www.nexusmods.com/overthehill/mods/<number>`, read on 2026-12-19. "Last updated" is the page's.
- **Permissions** quote the page's "Permissions and credits" section and the license file of the archive or the repository. This file cites them; no third-party file is copied into the repository.
- **Pack**: a mod is shipped in the pack only when its license and its author's page both allow it; otherwise the pack links to its page (ADR-009).

## Summary

| Mod | Version | Author | State | License | What is done |
|-----|---------|--------|-------|---------|--------------|
| Wet World | 0.31.2 | Winters | broken: 2 members | none, "ask before reusing or re-uploading" | R-5, pack links |
| ModConfigurator | 0.9.0 | Probastian | broken: 1 member | MIT on GitHub up to 0.7.2; Nexus asks permission | R-6, pack links |
| OTHCarStats | 1.0.1 | KoZi | broken: 2 members | MIT file in the archive, no public source; Nexus asks permission | R-7, pack links |
| Performance Fixes | 0.3.1 | Hansenbansen | one feature broken | none, Nexus asks permission | R-8, pack links |
| Salochi Core | 1.5.3 | Salochi | 11 members changed, patched locally | MIT, public source; the page asks for a link rather than a re-upload | R-14, pack links |
| Better Shadows | 0.10.2 | Winters | nothing missing | none, "ask before reusing or re-uploading" | kept, pack links |
| Dynamic Weather | 0.15.1 | Winters | nothing missing | same | kept, pack links |
| Fast Travel | 0.10.0 | Winters | nothing missing | same | kept, pack links |
| Improved Engine Sounds | 0.1.0 | Hansenbansen | nothing missing | none, Nexus asks permission | kept, pack links |
| Elevation | 0.1.0 | letulip | nothing missing | none, Nexus asks permission | kept, pack links |
| Upgrade Refund | 0.1.1 | NyanCat6666, after panlat | nothing missing, one call not checked | none, Nexus asks permission | kept, pack links; R-11 |
| OTH.PebbleMultiplier | 0.1.0 | this repository | nothing missing | MIT | in the pack |
| Disabled: Gunther's Plus, Over the Hill Unlimited, QuickShift, Salochi cars and fixes | | | see below | | R-10 |

## Loaders

- **BepInEx** 6.0.0-be.788 (commit `5b766a3`), the loader every mod runs on. LGPL-2.1, <https://github.com/BepInEx/BepInEx>. Its license allows the pack to ship it unchanged, with its license.
- **MelonBridge** 0.1.0, `BepInEx/plugins/MelonBridge/`: runs the MelonLoader mods on BepInEx. The user's own, MIT, <https://github.com/JordanOlivet/MelonBridge> (a private repository on 2026-12-19: it has to be public before the pack links to it or ships it). Its `MelonLoader.dll` is MelonBridge's implementation of the MelonLoader API, built from the same commit (`170255a`), not LavaGang's. `Tomlet.dll` 6.2.0 is SamboyCoding's TOML library, MIT, <https://github.com/SamboyCoding/Tomlet>.
- **MelonLoader** 0.7.3 by LavaGang (Apache-2.0), still in the game folder (`MelonLoader/`, `version.dll`) but turned off (`disable = true` in `UserData/Loader.cfg`): MelonBridge runs the mods in `Mods/` instead.

## Broken by the 2026-12-17 update

### Wet World

- **File**: `Mods/OTH.WetWorld.dll`, MelonLoader. `[MelonInfo]`: "Wet World" 0.31.2 by Johnathan.
- **Source**: Nexus Mods page 100, "Better Rain and Particles", created by Winters (uploaded by JWinterss), version 0.31.2, last updated 2026-10-29. The archive holds the DLL alone.
- **Permissions**: no license. The page: "This mod includes code by SquidFromWish. Please ask before reusing or re-uploading any part of it, and credit both authors."
- **State**: `MicroSplatDisplacementUtilities.GetAnimalVerticalOffset(Vector3, Vector3, TerrainTextureCache&)` and `CameraTerrainOffset.get_snowDisplacementScale()` are gone; the first logs a warning each frame.
- **Done**: R-5. Ask Winters for an update first; otherwise rewrite it from its behavior (ADR-004), crediting Winters and SquidFromWish as its inspiration. The pack links to page 100.

### ModConfigurator

- **File**: `Mods/ModConfigurator.dll`, MelonLoader. `[MelonInfo]`: "ModConfigurator" 0.9.0 by Probastian.
- **Source**: Nexus Mods page 62, "In-Game Melon Mod Configurator", by Probastian, last updated 2026-10-23; the page names 0.7.2, the archive holds 0.9.0. Its README points to <https://github.com/Probastian/oth-modconfigurator>.
- **Permissions**: the repository and the archive's README say MIT. The repository's last release and push are 0.7.2 (2026-10-22); the commit 0.9.0 was built from (`61d578a`) is not public. The Nexus page: no upload to other sites, "You must get permission from me before you are allowed to modify my files", "You must ask me before using my files to create forks/parallel versions". It credits Claude Code for the code.
- **State**: `ContextUISettingsMenu.get_InterfaceButton()` is gone; its Settings tab fails.
- **Done**: R-6. Ask Probastian first: an update, or the 0.9.0 source. The MIT license of 0.7.2 allows a fork in law, but the page asks for permission, so the fork waits for the answer. The pack links to page 62.

### OTHCarStats

- **File**: `Mods/OTHCarStats.dll`, MelonLoader. `[MelonInfo]`: "OTHCarStats" 1.0.1 by KoZi.
- **Source**: Nexus Mods page 95, "Car Stats", created by KoZi (uploaded by Qkizz), last updated 2026-10-30. The archive holds the DLL, a README, a changelog and a `LICENSE`; the three text files were extracted to the game folder's root.
- **Permissions**: the archive's `LICENSE` is MIT, "Copyright (c) 2026 KoZi", and its README says "MIT, see the LICENSE file" and explains how to build from source, but no public repository was found (GitHub search, 2026-12-19). The Nexus page: no upload to other sites, permission needed to modify, "You must ask me before using my files to create forks/parallel versions".
- **State**: `InventoryUtility.GetAllMountedParts(CarInfo)` and `VehicleCustomizationController.GetAllMountedParts()` are gone; the stats card fails.
- **Done**: R-7. Ask KoZi for an update, or for the source under its MIT license; otherwise rewrite it from its behavior (ADR-004): the README describes the card, its bars and their formulas in detail. The pack links to page 95 while the page forbids an upload elsewhere.

### Performance Fixes

- **File**: `Mods/OTHPerfFix.dll`, MelonLoader. `[MelonInfo]`: "Performance Fixes" 0.3.1 by Hansenbansen.
- **Source**: Nexus Mods page 68, "OTH Game Performance Improvements", by Hansenbansen, last updated 2026-10-26; the page names 0.3.0, the archive holds 0.3.1 and `PerformanceFixes-README.txt`.
- **Permissions**: no license. The Nexus page: no upload to other sites, permission needed to modify, ask before forks.
- **State**: `LightsController.Start` is gone, so its remote headlight shadows patch does not install (the Harmony warning in the log). Its other fixes use nothing missing.
- **Done**: R-8, for the remote headlight shadows only. Ask Hansenbansen first; otherwise rewrite that feature from its behavior (ADR-004). The pack links to page 68.

### Salochi Core (OTH Mod Manager)

- **File**: `BepInEx/plugins/Salochi/OTH.Core.dll`, BepInEx. `[BepInPlugin]`: `com.oth.core`, "OTH Mod Manager" 1.5.3. Installed by the Salochi Launcher (`.salochi-installed.json`).
- **Source**: Nexus Mods page 140, "Salochi Core", by SalochiOTH, last updated 2026-11-12. Source at <https://github.com/Salochi/oth-cars>; releases at <https://github.com/Salochi/oth-salochi-launcher>. A fork of OverTheHillPlus by legomaster188, <https://github.com/legomaster188/OverTheHillPlus-QoL>.
- **Permissions**: MIT, and the page invites use and modification, asking that a modified version shared get a different name. It also asks: "Please link to this page or the Salochi Launcher rather than re-uploading", so that players' copies stay up to date. OverTheHillPlus is MIT as well.
- **State**: the installed copy is patched locally with Mono.Cecil for issue Salochi/oth-cars#1 (open, no answer on 2026-12-19); `OTH.Core.dll.bak-profile-name` is a backup taken before one of those patches. It still uses 11 game members that changed (journal 2026-12-19-missing-members-tool). OTH.PebbleMultiplier's row on its MODS page depends on it (ADR-007).
- **Done**: R-14. Its license allows a fork under another name. The pack links to page 140, as the page asks; the local patch is not shared (ADR-004).

## Loaded without an error

None was played since the update.

- **Better Shadows**: `Mods/OTH.BetterShadows.dll`, "Better Shadows" 0.10.2 by Johnathan. Nexus page 84, "Better and Further Shadows", by Winters, last updated 2026-10-31. No license; same instructions as Wet World. Kept; the pack links to page 84.
- **Dynamic Weather**: `Mods/OTH.DynamicWeather.dll`, "Dynamic Weather" 0.15.1 by Johnathan. Nexus page 96, by Winters, last updated 2026-10-29. No license; same instructions. Kept; the pack links to page 96.
- **Fast Travel**: `Mods/OTH.FastTravel.dll`, "Fast Travel" 0.10.0 by Johnathan. Nexus page 89, "Unlockable Fast Travel", by Winters, last updated 2026-11-01. No license; same instructions. Kept; the pack links to page 89.
- **Improved Engine Sounds**: `Mods/OTHImprovedEngineSounds.dll`, "Improved Engine Sounds" 0.1.0 by Hansenbansen, with `ImprovedEngineSounds-README.txt` at the game folder's root. Nexus page 131, by Hansenbansen, last updated 2026-11-08; no archive left in the downloads. No license; the page asks permission to modify and forbids an upload elsewhere. Kept; the pack links to page 131.
- **Elevation**: `Mods/Elevation.dll`, "Elevation" 0.1.0 by letulip. Nexus page 127, "Elevation (Altimeter)", by letulip, last updated 2026-11-20. No license; the page asks permission to modify and forbids an upload elsewhere. Kept; the pack links to page 127.
- **Upgrade Refund**: `Mods/UpgradeRefund.dll`, "Upgrade Refund" 0.1.1, author field left as "you". Nexus page 168, "updated Upgrade Refund", by NyanCat6666, 2026-11-28: an update of page 123, "Upgrade Refund", by panlat, 2026-11-04; NyanCat6666 says AI disassembled the DLL to replace a missing parameter. No license; both pages ask permission to modify and forbid an upload elsewhere. One `Type.GetMethod` on `StateMerchantMenu` is not checked by the tool. Kept; the pack links to page 168. OTH.PebbleMultiplier's refund test waits on it (R-11).

## Ours

- **OTH.PebbleMultiplier** 0.1.0: `BepInEx/plugins/OTH.PebbleMultiplier.dll`, built from this repository, MIT. Nothing missing. In the pack.

## Disabled (R-10)

Renamed `*_disabled` after a trial; each is settled in R-10.

- **Gunther's Performance Plus**: `Mods/OTH.GunthersPlus.dll_disabled`, "Gunther's Performance Plus" 0.11.8-mp-beta1, author field "Custom local mod". Nexus page 154, "updated Gunther's performance plus", by GoblinSlayerMods, 2026-11-23, an update made with AI from the source of page 39, "Gunther's Performance Plus", by Juke45, 2026-11-01. No license; both pages ask permission to modify and forbid an upload elsewhere.
- **Over the Hill Unlimited**: `Mods/OverTheHillUnlimited.MelonLoader.dll_disabled`, 0.4.5 by t04glovern. Source <https://github.com/t04glovern/over-the-hill-unlimited>, MIT, 0.4.5's commit public; 0.4.6 released 2026-11-14. Nexus page 9 asks permission to modify and forbids an upload elsewhere: its license and its page disagree (ADR-009). Its `.pdb_disabled` lies beside it.
- **QuickShift**: `Mods/QuickShift.dll_disabled`, "QuickShift" 0.1.0, author field "Spencer". Nexus page 169, by LaValle00, 2026-11-30; `Mods/README.txt` is its archive's install note. No license; the page asks permission to modify and forbids an upload elsewhere.
- **Salochi cars**: `BepInEx/plugins/Salochi/`, Accessory Editor 1.1.1, Baja Bug 1.0.0, 4Runner (4th gen) 0.1.1, Tacoma TRD Pro (3rd gen) 0.2.0. Source <https://github.com/Salochi/oth-cars>, MIT; the car models are CC BY 4.0 by LagzDesign, 3DDomino and sadiqminhas (Sketchfab), credit required (Nexus page 137, Salochi Launcher, which asks for a link to that page or to the GitHub releases rather than a re-upload).
- **Salochi fixes**: Shift Fix 1.0.1 and Winch Fix 1.0.0, same folder. Nexus page 143, "Salochi Fixes", source <https://github.com/Salochi/oth-salochi-fixes>, MIT; the page asks for a link rather than a re-upload.
