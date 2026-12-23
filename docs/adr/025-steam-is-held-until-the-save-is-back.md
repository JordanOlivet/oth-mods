# ADR-025 — Steam is held until the save is put back, so its cloud never gets a run's save

**Date**: 2026-12-23 · **Status**: accepted · **Amends**: ADR-015 (its consequence on the cloud saves, which was wrong), ADR-023 (what surrounds the put-back)

ADR-015 says that Steam does not sync its cloud saves around a run, since the game is started outside Steam. It does: Steam follows any process that calls its API with the game's application number, and syncs the save when the last one ends. `tools/game.py` puts the save back a second or more later, so the cloud held the run's save, and Steam reported conflicts to the player on 2026-12-22 and 2026-12-23 (journal 2026-12-23-r25-steam-cloud).

## Decision

- Before the game starts, `tools/game.py` starts `tools/steam_hold.py`, a process of its own that calls `SteamAPI_InitFlat` in the game's own `steam_api64.dll` with the game's application number, and does nothing else. Steam then follows two processes, and syncs only when both ended.
- That process ends when the marker of the pending run (ADR-023) is gone, that is once the save is put back. It outlives `game.py`, since `launch` and `stop` are two runs of the tool.
- When it cannot start, the game is not started.
- After a cut run it lets go 60 s after the game ended: while it lives, Steam takes the game as running and does not let the player start it. The cloud may then get the run's save.
- Before each put-back, and after `restore` and `keep`, the tool starts it once more, for 3 s at least: it joins the hold that still lasts, or, after a cut run or a hold that ended during the run, has Steam sync the save that was chosen. When that one fails the tool warns and goes on: the save on the disk is what counts.

## Consequences

- Steam shows the player in the game a few seconds longer than the game runs.
- The tool reads a DLL of the game at its place in the game's folder; nothing of Steam's is changed, no file and no setting.
- It rests on how Steam behaves, seen in its logs (`gameprocess_log.txt`, `cloud_log.txt`), not on a documented contract. If Steam changes, the same logs show it: a sync that starts before the save is put back.

## Rejected alternatives

- Turning Steam Cloud off for the game, by hand or by `SetCloudEnabledForApp`: a setting of the player's account, which a cut run would leave off.
- Having Steam sync a second time after the put-back, without the hold: the run's save still reaches the cloud each time, and two uploads close to each other are when Steam reported a conflict.
- Writing Steam's own state (`remotecache.vdf`): its format is not ours, and a mistake there costs the player's cloud save.
- Running the game on a save folder of its own: rejected in ADR-023 already.
