# Steam log lines seen in R-25 (2026-12-23)

```
[2026-12-23 19:04:49] Remove 2929250 from running list
[2026-12-23 19:04:49] [AppID 2929250] Starting sync (up,AC Exit,)
[2026-12-23 19:04:49] [AppID 2929250] Upload complete in build list
```

The sync starts in the second the followed processes all end. A game that never called `SteamAPI_InitFlat` is not followed, so nothing holds it.
