# 2026-12-19 — Bootstrap

## Plan

- **Goal**: one repository to keep the Over the Hill mods the user and a friend play with working across game updates, since several authors stopped updating theirs.
- **Decided with the user**: one repository for every mod, PebbleMultiplier included (ADR-001); native BepInEx plugins (ADR-001); private for now, MIT, so it can be published (ADR-004 follows from it: rewrite from behavior, never from code); the mods disabled after a trial stay out for now (R-10); the first commits go straight to `main`, and the repository merges by rebase only.
- **Approach**: the layout, check and CI of OTH.PebbleMultiplier, proven there; the .NET 11 SDK, the one installed.
- **Test level**: the check itself, seen failing once on a file of 601 lines and on two decisions with one number, then passing; CI on the first push.
- **Risks**: an empty solution in the check's build and test steps (tried: `dotnet build` and `dotnet test` of an empty `.slnx` exit 0, with a NuGet warning).

## Found

The installed game's log, 2026-12-19, before any change:

- Wet World 0.31.2 (Johnathan): `MicroSplatDisplacementUtilities.GetAnimalVerticalOffset(Vector3, Vector3, TerrainTextureCache&)` and `CameraTerrainOffset.get_snowDisplacementScale()` are missing; the first logs a warning each frame, 86 719 lines in one session.
- OTHCarStats 1.0.1 (KoZi): `InventoryUtility.GetAllMountedParts(CarInfo)` and `VehicleCustomizationController.GetAllMountedParts()` are missing; the stats card fails.
- ModConfigurator 0.9.0 (Probastian): `ContextUISettingsMenu.get_InterfaceButton()` is missing; its Settings tab fails.
- Performance Fixes 0.3.1 (Hansenbansen): `RemoteHeadlightShadows` does not install (null method for Harmony).
- A Harmony warning, `LightsController.Start` not found, comes from a mod not identified yet.
- MelonBridge already logs the missing references of the MelonLoader mods it loads; R-3 extends this to every mod, without launching the game.

## Done

- The repository `JordanOlivet/oth-mods`, private, MIT, merging by rebase only (squash and merge commits off, branches deleted on merge).
- The docs: `CLAUDE.md`, ADR-001 to 004, `STATUS.md`, the roadmap with the work planned for the first pack (R-2 to R-9) and the disabled mods (R-10).
- The check and CI, taken from OTH.PebbleMultiplier: the solution is `oth-mods.slnx`, the SDK band 11.0 (`global.json`, `AnalysisLevel` `11.0-recommended`, CI `11.0.x`).

## Verified

- `uv run tools/check.py`: 7 steps passed on the first commit.
- Seen failing once: a Python file of 601 lines failed the file sizes step, and a second `004-*.md` failed the ADR numbers step (`number 4 is used by 004-duplicate.md, 004-rewrite-from-behavior.md`); both removed, the check passed again.
- CI on the first push to `main`: success, https://github.com/JordanOlivet/oth-mods/actions/runs/50522069187

## Not verified

- No agent review: the first commit went straight to `main` with the user's agreement, and its files are those of OTH.PebbleMultiplier, already reviewed there, with names and versions changed.
