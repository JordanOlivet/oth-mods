# ADR-022 — OTH.PebbleMultiplier leaves OTH Mod Manager's menu for OTH.ModSettings

**Date**: 2026-12-22 · **Status**: accepted · **Supersedes**: ADR-007

ADR-007 put the multiplier on OTH Mod Manager's MODS page, for want of a menu of our own. OTH.ModSettings is that menu.

## Decision

- OTH.PebbleMultiplier no longer registers with OTH Mod Manager: its entry carries a tag (ADR-020), and OTH.ModSettings shows it. `stubs/OTH.Core` is removed.
- The ON/OFF switch of OTH Mod Manager's page no longer applies to it: a player who had switched the mod off there gets it back on, and switches it off in OTH.ModSettings, or by setting the multiplier to 1.
- Without OTH.ModSettings the configuration file still sets the multiplier, live (ADR-006).

## Rejected alternatives

- Keeping both rows: two places to maintain, one of them against a third-party API that already broke in this game (issue Salochi/oth-cars#1).
