# ADR-018 — A rework improves on the original: its design is challenged between the spec and the code

**Date**: 2026-12-22 · **Status**: accepted · **Amends**: ADR-010 (what happens between the spec and the code)

ADR-010 takes a mod from its spec to its rework, and OTH.GarageStatistics reproduced the original's card. The user wants more from a rework: the original is taken up for what it lets the players do, and the rework is there to be useful and practical, not to copy it (the user's word, 2026-12-22, for every mod to come).

## Decision

- The spec still describes the whole original (ADR-010). It is the starting point of the design, not its target. It lists the original's limits and awkward points.
- Once the user has read the spec, and before the implementation plan, its features, interface and mechanics are challenged with the user, in a grilling when they want one: what is kept, changed, dropped or added, and why.
- The original's way is kept where it is the best one found, as a choice and not by default.
- The journal records the outcome. The implementing session works from the spec and that record; where they differ, the record wins.

## Rejected alternatives

- Reproducing the original in full, then improving it in a later release: the parts to replace are written and tested twice.
- Designing without a spec, from the need alone: the formulas, hook points and cases the original already met would be lost (ADR-010 rejected ADR-004 for it).
