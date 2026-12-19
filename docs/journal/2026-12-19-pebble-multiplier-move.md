# 2026-12-19 — Move OTH.PebbleMultiplier into oth-mods (R-2)

## Plan

- **Goal**: OTH.PebbleMultiplier lives in this repository with its history (ADR-001), and its old repository is archived.
- **Approach**: filter a clone of the old repository with `git filter-repo` down to what moves (the plugin, its tests, the OTH.Core stub, the OTH Mod Manager menu skill, the decisions and journals of its own), then replay its commits on top of `main` with `git cherry-pick`: no merge commit, so the pull request merges by rebase like any other. Then add the projects to the solution, renumber its decisions, fold its README and `CLAUDE.md` into this repository's. After the merge, the old repository's README points here and the repository is archived.
- **Decided with the user**: its decisions 003 to 005 become ADR-005 to 007, its 001 and 002 are not imported (ADR-002 and 003 carry the same platform and check); its open tests go to "Not scheduled" (R-11 to R-13), except multiplayer, which the user has tested and found working.
- **Test level**: unit (`PebbleMath`, in the check); the DLL built here compared with the one built from the old repository; end-to-end by the user in the game.
- **Risks**: the replayed commits do not build the mod, which joins the solution only after them; each still has to pass the check.

## Found

- Of the old repository's 18 commits, 14 touch something that moves; the 4 others touched only its roadmap, so the filter dropped them. Each imported commit keeps its author date and ends with `Imported-From: JordanOlivet/OTH.PebbleMultiplier@<sha>`, which leads to the full commit in the archived repository.
- The roadmap IDs (R-1 to R-7) in the commit messages and the three 2026-12-04 journals are the old repository's, not this one's.
- `dotnet sln add` refused the OTH.Core stub ("the folder 'stubs' already has a project named 'OTH.Core.csproj'") and wrote nothing; the `.slnx` is written by hand, flat like the old one.
- The .NET 11 SDK's analyzers (`AnalysisLevel` `11.0-recommended`, the old repository was on 10.0) raise nothing on the mod's code.
- Upgrade Refund loads since the game update (status, 2026-12-19), so the refund test (R-11) no longer waits on MelonBridge.

## Done

- The imported history, its journals renamed `2026-12-04-pebble-multiplier-*.md`.
- The three projects in `oth-mods.slnx`.
- The decisions renumbered (003→005, 004→006, 005→007, and references to 001 and 002 → ADR-002 and 003) in the decisions, the code comments, the journals and the skill; the index has their three lines, and ADR-002 is marked amended by 007.
- README: an install section and the mod's own section; `CLAUDE.md`: its architecture, hot path and gotchas; status; roadmap (R-11 to R-13).

## Verified

- `uv run tools/check.py` at the branch's tip: 7 steps passed, 27 unit tests.
- The check on each commit of the branch, in a detached worktree: every commit passed, the imported ones included (before the projects join the solution, the build and test steps have nothing to build). No new test, so none was seen failing: the code moved without a change.
- An agent without this session's context reviewed the branch: no blocking defect, three minor findings, all fixed in the commits they belong to: the old roadmap IDs in two imported journals' titles now say so, ADR-007 says why a decision dated 2026-12-04 amends ADR-002, and the README says how to play a test of the mod.
- The DLL built here and the one built from the old repository's `main` (`ff395b3`), decompiled with ilspycmd 11.2 against the OTH.Core stub, differ only in `AssemblyInformationalVersion`, which carries the source commit.

- After the merge (pull request 1, CI green on its head): the old repository's README points to oth-mods (its last commit), and `gh repo view JordanOlivet/OTH.PebbleMultiplier --json isArchived` gives `true`.

## Not verified

- The DLL built here in the game: its code is the one installed and tested on 2026-12-04, which loaded without an error on 2026-12-19.
