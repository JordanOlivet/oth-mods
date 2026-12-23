# 2026-12-23 — R-21 OTH.ModSettings: search, favorites, modified settings

## Plan (validated by the user, 2026-12-23)

Goal: find a setting without knowing its mod, keep the favorites at hand, and see at once what differs from the defaults.

- D.1: four fixed lines above the mods: Search, Favorites, Modified, then the Keys view that was there. The panel still opens on the last mod.
- D.2: the search covers every mod, by the setting's shown name, its name in the file, its section and its mod's name, whatever the accents and the capitals; the descriptions are left out. A pad cannot type: it goes through the last results.
- D.3: favorites are settings, not mods. Insert, the left stick's press, or a click on the footer's hint; a star marks the line. Kept in the menu's own file (ADR-026).
- D.4: the Modified view holds the keys and the advanced settings too. A setting put back to its default stays there until the player leaves the view, so it can be undone.
- D.5: a work DLL goes into the game for the checks, and v0.2.0's comes back at the end.

Steps: E.1 the building of the lines extracted, E.2 the Modified view, E.3 the favorites, E.4 the typed line extracted, E.5 the search, E.6 the checks in the game, the measure, the docs and the review. Level: unit for the core, command files in the game for the rest.

## Found

- The plan opened the search with Ctrl+F. In the game Ctrl+F opens the feedback page (`StateFeedbackMenu`), which closed the panel: the search is on F3. The files of the mods do not show such a key; the first run did.
- A view holds no setting of its own (`ModPage.View`): the reset of a whole mod, the conflicts of keys and the owner of a setting skip the views without a test for them.
- Dropping a search made the view under it anew: a Modified view whose only setting had just been reset came back empty with the selection on nothing, and the next key closed the panel on an error. Found by the review. The search now puts back the lines it was started from, which also keeps the line the player was on.
- Seven hints did not fit the footer at the keyboard in French: the first was cut, seen on a capture only. Four texts are shorter ("Défaut", "Annuler", "Mod", "Ret. arr.").
- The accents are folded by a table of ours, which does not depend on the culture data of the runtime the game hosts.

## Verified

- Unit: 27 more test cases for OTH.ModSettings (198 in all). Each new test was seen failing once: 17 bugs planted one at a time in a copy of the repository, and the two tests of the dropped search run before their fix.
- In the game, driven by OTH.CoDriver, on the final code, French game: `r21-1-views.cmd` then `r21-2-kept.cmd`, a second start that reads the favorite and the changed value back. The search without its accent, a value changed, a mark put and taken off at the keyboard and on the virtual pad, a search dropped, the two views, X on the Modified line that resets nothing, Enter that types where the pad's A goes to the results.
- The earlier command files whose mod lines moved by three pass again: `r6-e5-panel`, `r6-e6-editing`, `r6-e7-keys`, `r6-e7-kept-input`, `r6-e8-1` to `-3`, `r6-e9-1` and `-2`, `r6-e10-own-mods`, `r6-e10-live`, `v020-advanced`, `v020-hold-time`, `v020-quit-open`, `v020-english` (an English game).
- Cost of `Update` with the panel open, `r6-e5-panel.cmd`, v0.2.0 and R-21 in turn, back to back, on a machine where a Minecraft client of another session ran as well:

| Run | Frames | Mean (ms) | Worst (ms) |
|-----|--------|-----------|------------|
| v0.2.0, 1st | 281 | 0.386 | 84.0 |
| R-21, 1st | 279 | 0.453 | 100.4 |
| v0.2.0, 2nd | 283 | 0.455 | 101.9 |
| R-21, 2nd | 281 | 0.474 | 106.4 |

R-21's mean is 0.04 ms above v0.2.0's, less than the 0.07 ms between the two runs of v0.2.0. The worst frame is the one that opens the panel.

- The game folder got the DLLs it had before back, compared by hash.

## Not verified

- A real pad, the left stick's press above all; multiplayer.
- The look, which the user judges on the captures.
- The texts of the search and of the views on screen in an English game: `v020-english.cmd` reads the mods' pages, not the views.
- The cost of a frame where a character is typed in the search, not measured apart.

## Closed

Merged on 2026-12-23 by PR #12, on the user's word: `66ef6c8`, `63f6dfd` and `941c5c3` (extractions), `3b0349a` (the Modified view), `2f9c489` (the favorites), `406da44` (the search), `65d8a19` (the command files), `8acfe2e` (the docs). The points above not verified are settled at v0.2.1's release. The user saw the captures' folder and gave no word on the look apart from the merge.
