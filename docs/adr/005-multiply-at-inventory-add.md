# ADR-005 — Multiply pebbles where the game adds them to the inventory, during play only

**Date**: 2026-12-04 · **Status**: accepted

## Context

Pebbles are an inventory item whose id is `PlayerInventoryManager.MoneyItemId`. The user wants every gain multiplied, refunds included. Run in the game, the meteorite reward and a point of interest reward both call `PlayerInventory.AddItem(uint itemId, int count, bool inUse, bool isNew, ProfileSave profile)` with the money id and `profile` null; the UpgradeRefund mod calls the same method with the money id. That method is also called when a new save is built and when an old save is migrated.

## Decision

- One Harmony prefix on that `AddItem` overload multiplies `count` when the item is the money item, the count is positive, and `profile` is null. The product saturates at `int.MaxValue`.
- A call with a `profile` is taken as writing into a save being built (new game, migration): its count is left as is, so a migration does not multiply a balance the player already has. The game methods that build saves take the `ProfileSave` as a parameter; that they pass it on to `AddItem` was not seen in a run (journal 2026-12-04-pebble-multiplier-bootstrap).
- The rule lives in `PebbleMath`, free of BepInEx, and is unit-tested; the patch only reads the game's state and asks it.
- The multiplier is a whole number in `BepInEx/config/oth.pebblemultiplier.cfg`, 2 by default, read at game start. Below 1, the plugin logs a warning and uses 1.

## Rejected alternatives

- Patching each source (the meteorite RPC's `playerPrize`, `PointOfInterestReward.GetPebblesCount`, the refund mod): more patches, and a source added by a game update would be missed. In multiplayer the meteorite RPC also crosses the network, so a host and a client both running the plugin could multiply twice.
- Watching the balance and topping up its increases: it cannot tell a gain from a save load, and it would fight the game's own UI animation.
