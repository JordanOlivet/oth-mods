---
name: steam-cloud-save-sync
description: Use when Steam Cloud syncs or conflicts on a game save.
category: game-testing
---

# Steam Cloud and a test run's save

Steam uploads a game's save when the last process it follows for that game ends (`AC Exit` in `cloud_log.txt`). Any save written during a test run therefore reaches the cloud unless Steam is held until the player's save is back.

- A run or launch holds Steam through a process that calls `SteamAPI_InitFlat` with the game's app id, from before the game starts until the save is put back (`tools/steam_hold.py`, ADR-025). A cut run lets go after about 60 s.
- Check a sync on Steam's logs, never on the game's: `gameprocess_log.txt` lists the followed processes, `cloud_log.txt` gives `Starting sync (up,AC Exit,)` and `Upload complete`, and the save's SHA-1 in `remotecache.vdf` must equal the player's local save after each run.
- A sync that starts before the put-back is a defect, even when the save looks right afterwards.
- Limit: a hold that ends during a run lets the run's save reach the cloud until the next put-back replaces it. Say so in the report.

Log lines seen in practice: `references/steam-log-lines.md`.
