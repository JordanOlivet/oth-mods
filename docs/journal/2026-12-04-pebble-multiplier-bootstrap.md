# 2026-12-04 — Bootstrap and the pebble multiplier

## Plan

- Goal: a BepInEx plugin for Over the Hill that multiplies every pebble gain by a configured whole number, refunds included, in a private repository on the common rules.
- Approach: the `project-bootstrap` skill, modelled on MelonBridge. Settled with the user: name OTH.PebbleMultiplier, MIT, private on GitHub, first commits straight to `main`, merge by rebase only, refunds multiplied.
- Test level: unit for the multiplication rule; end-to-end by hand in the game, played by the user.
- Risks: finding every path that adds pebbles in an IL2CPP game, where method bodies cannot be read from the interop assemblies.

## Found

- The game is IL2CPP with BepInEx 6.0.0-be.788; `BepInEx/interop/Assembly-CSharp.dll` was decompiled with ilspycmd 11.2 into the scratchpad, for signatures only (interop bodies are native calls).
- Pebbles are the inventory item `PlayerInventoryManager.MoneyItemId`, id 1608550983 in this install. `InventoryItem.Count` is a plain field: a write to it cannot be patched.
- `ContextUIPebblesLabel.PEBBLES_ADDED_MAX_AMOUNT` is in the UI label, not a cap on gains.
- `XrefScanner.UsedBy` on `AddItem(uint, int, bool, bool, ProfileSave)` listed: `ProfileSave.InitializePlayerInventory` (from `StartNewSave`), `ProfileSaveMigration.MigrateV3ToV4`, `EnsurePlayerHasAllStartingItems` (from `MigrateV5ToV6`), `DlcManager.MountDefaultLivery`, `CarMilestones.Grant`, `PlayerInventoryManager.TryBuyItem`, `CheatsController`, `StateMerchantMenu.OnSelectVehicleButtonClickOrSubmit`. No reward: the scan misses callers.
- `XrefScanner.XrefScan` on `PointOfInterestReward.UnlockReward` crashed the game (`AccessViolationException` in `XrefGlobalClassFilter`, `BepInEx/ErrorLog.log`). The crashing build was removed from the game at once.
- A diagnostic build hooked 18 candidate methods with a generic prefix and postfix that logged the arguments and the balance before and after. Played by the user, without any multiplier:
  - meteorite: `Meteorite.RPC_CompleteObjectiveForLocalPlayer(playerPrize=15)` → `AddItem(itemId=1608550983, count=15, profile=null)`, balance 15 → 30;
  - crate (point of interest): `PointOfInterestReward.UnlockReward(rewardItem)` → `AddItem(itemId=1608550983, count=5, profile=null)`, balance 30 → 35;
  - loading the save called no money `AddItem`; no balance change happened outside the hooked methods.
- UpgradeRefund (a MelonLoader mod in `Mods/`) references `AddItem`, `get_MoneyItemId` and `TryRefund`, read with a byte grep of its DLL.

## Done

- Repository: `.gitattributes`, `.gitignore`, MIT license, README, `CLAUDE.md`, three ADRs, roadmap, status, this journal; check `tools/check.py` with a unit test step; CI workflow.
- `PebbleMath` (the rule, ADR-005), `MoneyPatch` (the Harmony prefix, game types by name, ADR-002), `Plugin` (configuration `Multiplier`, 2 by default).
- Unit tests `PebbleMathTests`, 9 cases.

## Verified

- Unit tests: `dotnet test` gives 9 passed. Seen failing: the saturation and the non-positive guard broken in `Multiply` failed `SaturatesInsteadOfOverflowing` and `LeavesANonPositiveCountUnchanged(-5)`; `CountToAdd` written first without its two conditions failed `LeavesOtherItemsUnchanged` and `LeavesPebblesWrittenIntoAProfileUnchanged`.
- The plugin loads in the game: `OTH.PebbleMultiplier 0.1.0 loaded: pebble gains x2` (first build, with the AddItem patch).
- The multiplied gain in the game, played by the user with the committed build: a meteorite gave +40 on screen instead of +20, and `LogOutput.log` shows `Pebbles +20 x2 = +40`, with no error from the plugin. Loading the save did not change the balance.

- CI on GitHub (Ubuntu): no run appeared for the first pushes during a GitHub Actions delay; the runs came later and passed, 47241851803 for `4fcf8cf` and 47242381156 for `62bdedd`.

## Not verified

- Refunds: UpgradeRefund is a MelonLoader mod, and MelonLoader mods do not run in this install until MelonBridge loads them.
- Point of interest rewards with the multiplier (seen going through `AddItem` without it), car milestones, animal and region rewards, multiplayer: not played.
- That save building and migration pass a `ProfileSave` to `AddItem`: no new game or migration was run.
