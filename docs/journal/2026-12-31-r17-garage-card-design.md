# 2026-12-31 — R-17 OTH.GarageStatistics: a design of our own

OTH.GarageStatistics was written before ADR-018 and reproduces OTHCarStats' card. This subject decides what suits the two players and reworks the rest.

## Plan (to be validated by the user before any code)

Goal: the card gives its answers without mental arithmetic, compares the cars as they really are, speaks the game's language, and takes fewer keys. Released with v0.3.0 as OTH.GarageStatistics 0.3.0.

Steps, each one or more commits that pass the check, on the branch `r17-garage-card-design`:

- [ ] E.1 Preview "before → after": the index ("842 → 785"), the class when it changes ("S → A"), the bars' values ("66 → 49"). Bars keep their green or red segment.
- [ ] E.2 Real cars in the comparison: the compared car in its owned configuration, else stock with its suffix; the shown car always as it is. The setting `CompareStockVsStock` goes. The compared column shows its value even when it equals the shown car's.
- [ ] E.3 Pinning: C, or View on a pad, pins the highlighted car of the list as the compared car; on the pinned car it stops the comparison; on the other pages of the menu it turns the comparison off, and on again with the last pinned car. A pad's long press still stops it. The previous and next car keys go. The pinned car shown itself has no compared column and says it is the pinned one.
- [ ] E.4 One key for the tabs: V switches between the two, as R3 does on a pad. The two digit keys go.
- [ ] E.5 French when the game is in French, English for any other language, as OTH.ModSettings does; the decimal comma and "ch" go with the French.
- [ ] E.6 Readability: a darker background over the game's own, lighter grey labels. Judged by the user on captures.
- [ ] E.7 The schematic draws the car's own icon (`CarInfo.Icon`), placed and scaled by the two wheels found in its pixels; the box stays as the fallback, with a warning, when two wheels are not found.
- [ ] E.8 The end-to-end files follow, the README, `STATUS.md`, `CLAUDE.md`, the cost of `Update` measured before and after, the version.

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
