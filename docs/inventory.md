# Inventory of the installed mods

What is installed in the game folder of this machine, where each mod comes from, how it stands after the last game update, and whether it is reworked here (R-4). The friend's install is not recorded: the install note of each release says what to install (ADR-009).

- **As of** 2026-12-19, game updated on 2026-12-17.
- **State** comes from the missing members tool (ADR-008) and `BepInEx/LogOutput.log`. "Nothing missing" is static only: no mod was played since the update.
- **Version** is the DLL's `[MelonInfo]` or `[BepInPlugin]`; **author** and **source** are the mod's page. A Nexus page is `https://www.nexusmods.com/overthehill/mods/<number>`; the number is also in the name of the mod's archive in the downloads.
- **License** is the license file of the archive or the repository, then the page's "Permissions and credits". A rework does not depend on it (ADR-010); its credit does.

## Loaders

- **BepInEx** 6.0.0-be.794 since 2027-01-01 (be.788 before), which every mod runs on. LGPL-2.1, <https://github.com/BepInEx/BepInEx>.
- **MelonBridge** 0.1.0, `BepInEx/plugins/MelonBridge/`: runs the MelonLoader mods of `Mods/` on BepInEx, with SamboyCoding's Tomlet 6.2.0 (MIT). The user's own, MIT, <https://github.com/JordanOlivet/MelonBridge>, public since 2026-12-20. oth-mods no longer needs it once the reworks are done.
- **MelonLoader** 0.7.3 by LavaGang, Apache-2.0: still in the game folder but turned off (`disable = true` in `UserData/Loader.cfg`).

## Mods

| Mod | Version | Author | Source | State | Rework | License |
|-----|---------|--------|--------|-------|--------|---------|
| OTHCarStats | 1.0.1 | KoZi | Nexus [95](https://www.nexusmods.com/overthehill/mods/95) | broken: 2 members gone, its stats card fails; renamed `OTHCarStats.dll_disabled` since R-7 | R-7: OTH.GarageStatistics | MIT file in the archive, no public source; the page asks before a fork; the rework is no fork, its code is our own (ADR-010), so none was asked |
| ModConfigurator | 0.9.0 | Probastian | Nexus [62](https://www.nexusmods.com/overthehill/mods/62), <https://github.com/Probastian/oth-modconfigurator> | broken: 1 member gone, its Settings tab fails | R-6: OTH.ModSettings | MIT on GitHub up to 0.7.2, 0.9.0's source not public; the page asks before a fork |
| Wet World | 0.31.2 | Winters, with code by SquidFromWish | Nexus [100](https://www.nexusmods.com/overthehill/mods/100) | broken: 2 members gone | R-5 | none; the page asks before reuse, and credit to both authors |
| Performance Fixes | 0.3.1 | Hansenbansen | Nexus [68](https://www.nexusmods.com/overthehill/mods/68) | its remote headlight shadows patch does not install; renamed `OTHPerfFix.dll_disabled` since R-8 | reworked as OTH.PerformanceTuning (R-8) | none; the page asks before a fork |
| Salochi Core (OTH Mod Manager) | 1.5.3 | SalochiOTH | Nexus [140](https://www.nexusmods.com/overthehill/mods/140), <https://github.com/Salochi/oth-cars> | turned off by the user on 2027-01-02, OTH.ModSettings taking its place; 11 members changed | no, stays off (R-14 dropped) | MIT; the page asks for a link rather than a re-upload |
| Better Shadows | 0.10.2 | Winters | Nexus [84](https://www.nexusmods.com/overthehill/mods/84) | nothing missing | no | none; as Wet World |
| Dynamic Weather | 0.15.1 | Winters | Nexus [96](https://www.nexusmods.com/overthehill/mods/96) | nothing missing | no | none; as Wet World |
| Fast Travel | 0.10.0 | Winters | Nexus [89](https://www.nexusmods.com/overthehill/mods/89) | nothing missing | no | none; as Wet World |
| Improved Engine Sounds | 0.1.0 | Hansenbansen | Nexus [131](https://www.nexusmods.com/overthehill/mods/131) | nothing missing | no | none; the page asks before a change |
| Elevation | 0.1.0 | letulip | Nexus [127](https://www.nexusmods.com/overthehill/mods/127) | nothing missing | no | none; the page asks before a change |
| Upgrade Refund | 0.1.1 | NyanCat6666, updating panlat's ([123](https://www.nexusmods.com/overthehill/mods/123)) | Nexus [168](https://www.nexusmods.com/overthehill/mods/168) | nothing missing; one reflection call not checked | no; its refunds are multiplied by OTH.PebbleMultiplier (R-11) | none; both pages ask before a change |
| OTH.PebbleMultiplier | 0.2.0 | this repository | `src/OTH.PebbleMultiplier` | runs (2026-12-22) | ours | MIT |
| OTH.GarageStatistics | 0.3.1 | this repository | `src/OTH.GarageStatistics` | runs (2027-01-02) | ours, from OTHCarStats | MIT |
| OTH.PerformanceTuning | 0.1.0 | this repository | `src/OTH.PerformanceTuning` | runs (2026-12-29) | ours, from Performance Fixes | MIT |
| OTH.ModSettings | 0.3.0 | this repository | `src/OTH.ModSettings` | runs (2027-01-02) | ours, from ModConfigurator | MIT |
| Gunther's Performance Plus | 0.11.8-mp-beta1 | GoblinSlayerMods, updating Juke45's ([39](https://www.nexusmods.com/overthehill/mods/39)) | Nexus [154](https://www.nexusmods.com/overthehill/mods/154) | disabled after a trial | no, stays off (R-10 dropped) | none; both pages ask before a change |
| Over the Hill Unlimited | 0.4.5 | t04glovern | Nexus [9](https://www.nexusmods.com/overthehill/mods/9), <https://github.com/t04glovern/over-the-hill-unlimited> | no longer used (the user's word, 2026-12-22): 0.4.5 disables itself in the current game ("Couldn't apply the player cap patches"); 0.4.6 is out, not tried | no | MIT on GitHub; the page asks before a change |
| QuickShift | 0.1.0 | LaValle00 | Nexus [169](https://www.nexusmods.com/overthehill/mods/169) | disabled after a trial | no, stays off (R-10 dropped) | none; the page asks before a change |
| Salochi cars: Accessory Editor, Baja Bug, 4Runner, Tacoma TRD Pro | 1.1.1, 1.0.0, 0.1.1, 0.2.0 | Salochi (GitHub owner) | Salochi Launcher, Nexus [137](https://www.nexusmods.com/overthehill/mods/137); <https://github.com/Salochi/oth-cars> | disabled after a trial | no, stays off (R-10 dropped) | MIT; the car models CC BY 4.0 (LagzDesign, 3DDomino, sadiqminhas), credit required |
| Salochi fixes: Shift Fix, Winch Fix | 1.0.1, 1.0.0 | Salochi (GitHub owner) | Nexus [143](https://www.nexusmods.com/overthehill/mods/143), <https://github.com/Salochi/oth-salochi-fixes> | disabled after a trial | no, stays off (R-10 dropped) | MIT; the page asks for a link rather than a re-upload |

## Notes

- The MelonLoader mods are in `Mods/`, the BepInEx ones in `BepInEx/plugins/` (Salochi's in `BepInEx/plugins/Salochi/`); a disabled one is renamed `*_disabled`.
- Winters' four DLLs declare the author "Johnathan"; QuickShift's "Spencer"; Upgrade Refund's the template's "you". The table gives the pages' names, which a rework credits.
- Salochi Core is a fork of OverTheHillPlus by legomaster188, MIT, <https://github.com/legomaster188/OverTheHillPlus-QoL>: a rework of it credits both.
- Salochi Core's installed copy is patched locally for issue Salochi/oth-cars#1, still open; the patch is not shared. OTH.PebbleMultiplier no longer needs it since its 0.2.0 (ADR-022).
- Upgrade Refund's update was made by disassembling panlat's DLL, its page says; Gunther's Performance Plus' by an AI from Juke45's source.
- `BepInEx/config/com.bepis.bepinex.configurationmanager.cfg` is left from a trial of BepInEx's Configuration Manager, whose DLL is gone.
