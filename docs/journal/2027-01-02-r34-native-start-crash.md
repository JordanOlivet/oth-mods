# 2027-01-02 — R-34 The native Linux version's crash at its start

The cause is in BepInEx, not in our mods: Dobby 1.0.5, the library that places its native hooks, maps memory pages over .NET's own. Found in the code and in others' reports, reproduced outside the game, then measured on the Steam Deck.

## The cause

- To hook a function, Dobby needs a page within 2 GB of it. On Linux it asks for the page at "function - 2 GB", then "- 1 GB", with `MAP_FIXED`, which replaces whatever is mapped there (`search_near_blank_page` and `OSMemory::Allocate`, BepInEx/Dobby v1.0.5). Windows is not concerned: `VirtualAlloc` refuses a taken address.
- .NET 6 reserves up to 2 GB just below `libcoreclr.so` for its code and its libraries, and fills it from the bottom after a random offset (`TryReserveInitialMemory`, dotnet/runtime v6.0.7). Dobby's pages land in it at every start; whether they land on something in use changes from start to start.
- Known upstream: [BepInEx/Dobby#18](https://github.com/BepInEx/Dobby/pull/18), open since 2026-10-21, replaces `MAP_FIXED` with `MAP_FIXED_NOREPLACE`. Another modder read the same conflict in core dumps of this game ([die-kollektion#4](https://github.com/aaronsb/die-kollektion/pull/4)). BepInEx be.794 is the newest build and still takes Dobby 1.0.5.
- be.788's crash, at every start, was another bug: Il2CppInterop hooked the wrong function on this game ([Il2CppInterop#290](https://github.com/BepInEx/Il2CppInterop/pull/290), which be.794 has).

## Measured

Steam Deck, SteamOS kernel 7.2.15, be.794, oth-mods v0.3.0's four mods, 2027-01-02 from 03:04 to 03:27. The starts of each series were interleaved, outside Steam, on a copy of the save. A start is good when "Chainloader startup complete" is logged and the game still runs 5 s later. "Corrected rule" is a small preloaded library that applies #18's rule to Dobby's calls only; `libdobby.so` is the shipped file in every row.

| Setup | Crashes |
|-------|---------|
| as shipped | 3 of 20 |
| as shipped, Dobby's pages written down | 2 of 21 |
| corrected rule | 0 of 41 |

- 5 of 41 against 0 of 41: 2.8 % by chance alone (Fisher, one-sided). The pages say more than the count.
- Of the 21 watched starts, the 19 good ones put 22 pages each and the 2 crashed ones 2, every page on an address already taken. With the corrected rule, each start keeps 2 pages, both on free addresses.
- The first page, placed before any mod loads, was aimed at a loaded .NET library in 2 of the 21 watched starts and in 3 of the 41 with the rule. Without the rule both crashed: one on `System.Linq.dll`, with the `BadImageFormatException` on that very file seen in the launcher's trial, one on `System.Private.CoreLib.dll`. With the rule the 3 ran.
- Without any mod, one start watched: 4 pages in .NET's memory. So BepInEx alone is exposed, with fewer pages; no crash was seen without a mod (0 of 4 in the launcher's trial, 0 of 2 here).
- Outside the game, in WSL, with the Deck's `libdobby.so` (same SHA-256): a mapping put at the two addresses is overwritten, 4096 bytes each, in 6 runs of 6, and left whole in 3 of 3 with the rule, the hook working.

## For the players

The launcher 0.1.2 installs BepInEx with a corrected `libdobby.so`, and corrects the one already installed (the user's word, 2027-01-02; oth-launcher's ADR-005, [its PR 2](https://github.com/JordanOlivet/oth-launcher/pull/2)). Until then the release notes of v0.3.0 and the README told them to start the game again. Our measures are [on Dobby#18](https://github.com/BepInEx/Dobby/pull/18#issuecomment-8306921712).

- With nothing free within 2 GB of the hooked function, the layout die-kollektion#4 reports, a library built from #18 alone crashes as it hooks (3 runs of 3 in WSL, all the memory in reach taken first), where 1.0.5 replaces a mapping and goes on. So ours has a second change: it then does what 1.0.5 does, and logs it.
- On the Steam Deck the same day, 13:20 to 13:33, with v0.3.0's four mods, the launcher correcting the real game folder first:

| Library | Crashes |
|---------|---------|
| built from #18 alone | 0 of 30 |
| the one shipped, with both changes | 0 of 15 |

- 15 of these 45 starts were watched: 39 requests for an address already taken, all refused, and no mapping replaced.

## Ruled out

- A mod or a setting to avoid: the first page is placed before the mods. Fewer hooks only lower the odds. Performance Tuning was not tried apart.
- Funchook, the other provider in BepInEx's configuration: the Linux zip does not ship it.

## Not verified

Accepted by the user on 2027-01-02: the starts from Steam, a long session and the game closed normally, with the corrected library.

- The game itself with no free page within 2 GB of its code: tried in a test program only, not met in 87 starts. Such a player keeps the crash now and then.
- Starts from Steam, a map loaded, a long session, MelonBridge with the corrected library, and whether Gunther's Performance Plus's crash on native is the same.
- The game's end: 4 starts counted as good, 2 of them with the rule, left a core dump when the script closed the game, all with the same stack, in the game's code and Unity's. It is not the crash at the start; whether a player who quits normally meets it is not known.
