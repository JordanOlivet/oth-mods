# 2026-12-31 — R-17 OTH.GarageStatistics: a design of our own

OTH.GarageStatistics was written before ADR-018 and reproduces OTHCarStats' card. This subject decides what suits the two players and reworks the rest.

## Plan (validated by the user on 2027-01-01)

Goal: the card gives its answers without mental arithmetic, compares the cars as they really are, speaks the game's language, and takes fewer keys. Released with v0.3.0 as OTH.GarageStatistics 0.3.0.

Steps, each one or more commits that pass the check, on the branch `r17-garage-card-design`:

- [x] E.1 Preview "before → after": the index ("842 → 785"), the class when it changes ("S → A"), the bars' values ("66 → 49"). Bars keep their green or red segment.
- [x] E.2 Real cars in the comparison: the compared car in its owned configuration, else stock with its suffix; the shown car always as it is. The setting `CompareStockVsStock` goes. The compared column shows its value even when it equals the shown car's.
- [x] E.3 Pinning: C, or View on a pad, pins the highlighted car of the list as the compared car; on the pinned car it stops the comparison; on the other pages of the menu it turns the comparison off, and on again with the last pinned car. A pad's long press still stops it. The previous and next car keys go. The pinned car shown itself has no compared column and says it is the pinned one.
- [x] E.4 One key for the tabs: V switches between the two, as R3 does on a pad. The two digit keys go.
- [x] E.5 French when the game is in French, English for any other language, as OTH.ModSettings does; the decimal comma and "ch" go with the French.
- [x] E.6 Readability: a darker background over the game's own, lighter grey labels. Judged by the user on captures: accepted on 2027-01-01.
- [x] E.7 The schematic draws the car's own icon (`CarInfo.Icon`), placed and scaled by the two wheels found in its pixels; the box stays as the fallback, with a warning, when two wheels are not found.
- [x] E.8 The end-to-end files follow, the README, `STATUS.md`, `CLAUDE.md`, the cost of `Update` measured before and after, the version.

Tests: E.1 to E.5 and the wheel finding of E.7 are pure logic, covered by unit tests seen failing first. What the game gives (the icon's pixels, the owned parts, the language, the keys) is covered end to end by the files `e6` to `e10a`. The look is judged by the user on the captures.

Risks:

- An icon's pixels may not be readable from the processor: they are then copied through a render texture. If that fails too, the box stays.
- The icon is drawn stock: a lift moves the center of gravity's symbol, not the drawn body.
- V is `ResetVehicle` while driving. The mechanic menu should not hear it; to be checked in the game before the key is kept.
- Players who changed a removed key or setting lose that choice: its line stays unused in the configuration file.

## Decided with the user (2026-12-31)

All four uses of the card count: choosing an upgrade, choosing a car, comparing two cars, and the driving data. So nothing is dropped from the content.

| Point | Decision |
|---|---|
| Upgrade preview | "before → after" everywhere, instead of the current value and the difference |
| Comparison | the cars as they are, with their mounted parts when owned |
| Choosing the compared car | C pins the car highlighted in the game's list; no more stepping through the 21 cars |
| Language | French in a French game |
| Tabs | one key instead of two |
| Driving tab | every line stays |
| Schematic | the car's own silhouette instead of the same box for every car |
| Background | darker, with lighter grey labels |

## Found while preparing

- The preview showed the current index beside the difference only ("−57, S 842"): the result, 785, was never written.
- The compared column was empty when both cars had the same value, which read as missing data.
- The game's car icons are side views, all with the front on the right. On a full size capture of the 14 icons on screen, the two lowest runs of opaque pixels are the two wheels every time, with the axles at 18 to 26 % and 77 to 86 % of the width.
- Keys, from the bindings in the game's `global-metadata.dat`: Tab is taken in the garage (`ToggleUpgradeVisibility`), V only by `ResetVehicle`. V, C and B, for the tabs, the comparison and the marker, are neighbours on AZERTY and QWERTY keyboards, and their caps read the same on both.

## Done (2027-01-01)

- V in the garage, with the installed 0.2.0: the menu stays open and the picture does not change. V is kept.
- The side view: an icon is copied through a render texture and read once per session, when its car first shows on the Driving tab. A walk of the whole list read the 21 cars, two wheels found on each, no warning. The box on wheels stays as the fallback, seen in the unit tests only: no car of the game needs it.
- The center of gravity's height moved from beside the drop line, where it ran over the front wheel, to under the weight split, after the symbol it measures.
- Found by comparing with the car being driven: its index as the compared car was 838, and 842 alone, because the first came from its configuration and the second from the car itself. The compared car is now read from the car itself when it is the live one: 842 both ways (`tests/e2e/r17-live-compared.cmd`).
- The background's shade went from 0.55 to 0.72 opaque after a first look at the captures: the garage's decorations still showed behind the texts. The arrow between the two indexes stands halfway since the same look.

### Tests seen failing

- E.1: 6 tests fail on the code of before.
- E.2 to E.4: 8 bugs planted one at a time, each caught.
- E.5: 4 planted, each caught.
- E.6 and E.7: 8 planted, 7 caught at once. The eighth, a car accepted with three runs of pixels at its lowest row, passed: the test's icon was refused for its wheelbase instead. The icon was changed and the bug is caught.
- The compare key's hint, after the review: the old label planted back, caught.

### In the game

On the build of commit ca65498, before the review's fixes: `r17-english`, `e10-marker`, `e10a-pad`, `r17-live-compared`, `e6-card`, `e7-parts`, `e8-compare`, `e9-driving` and `v020-hold-time` pass. The other three stopped there: the user needed the machine.

On the version after the review (d3ea620), the same day: `e8-compare`, `e10a-pad`, `r17-live-compared`, `r17-english`, `e6-card`, `e7-parts`, `e9-driving`, `e10-marker`, `v020-hold-time`, `r6-e7-keys`, `r6-e10-own-mods` and `r6-e10-live` pass, with no warning of the mod. Captures read: `e8-compare`, `e10a-compare`, `r17-english`, `r17-english-driving`; every text is whole, the pad's longest footer included.

Cost, `e10-marker.cmd`, whose menu opens twice, 0.2.0 and the reviewed version in turn on a machine with no other game (0.2.0 with the file as it was on `main`, since the tab key changed):

| Run | First visit | Second visit |
|---|---|---|
| 0.2.0 | 1388 frames, mean 0.111 ms, worst 42.8 ms | 657 frames, mean 0.037 ms, worst 4.8 ms |
| 0.3.0 | 1387 frames, mean 0.117 ms, worst 38.9 ms | 655 frames, mean 0.036 ms, worst 4.3 ms |
| 0.2.0 | 1381 frames, mean 0.114 ms, worst 40.8 ms | 659 frames, mean 0.037 ms, worst 4.0 ms |
| 0.3.0 | 1384 frames, mean 0.119 ms, worst 40.6 ms | 660 frames, mean 0.037 ms, worst 4.5 ms |

About 0.005 ms more per frame on the first visit, which reads the car's icon on the Driving tab; nothing on the second. An earlier single run, with the review working on the machine, had given one frame of 64.9 ms on the second visit: it did not come back.

### Review by an agent without the context

No crash and no wrong value found. Fixed: the compare key's hint says "Pin car" where a press pins the car shown and so removes its comparison; the warning of an unreadable live car says what the card does then; a missing game language logs a warning; the footer's hints hold one key cap, since no control has two any more; the icon's sprite is a plain rectangle.

A second agent read the commits made since. Fixed: an icon that failed to be read, tried again at each rebuild since the first review, would have waited on the graphics card and lost a texture each time; it is now given up until the game restarts, and the warning says so. `e9-driving` ran again after it.

Kept, with the reason:

- C on the upgrades resumes with the remembered car even when it is the car shown: the card then says it is the pinned one.
- "Stop comparing" shows when the remembered car has no stock spec: the 21 cars have one, and a warning says it.
- `CardSource` keeps three values of the build in fields: they are set at the start of each build.

### Not verified

- The paths of a failed read (the live car, an icon, the game's language): no run meets one.
- The box on wheels in the game, an index whose class changes with a part, a real pad, multiplayer.
