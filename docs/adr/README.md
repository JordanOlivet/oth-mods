# Architecture Decision Records

One file per structuring decision, `NNN-title.md`. This index has one line per decision. Decisions are **binding**. A decision file is never rewritten: a new decision amends or supersedes it, and this index marks the old one.

- **Status** here says whether a decision still holds: `active`, or `superseded by NNN`. "amended by" names the later decisions that change a part of it: read them with it.
- The status line inside a file is the one it was written with.
- A file is one line per paragraph and per list item, with no hard wrap.
- To add a decision: take the next free number on your branch, write the file, add its line here, and mark the decisions it amends or supersedes. The check fails when two files share a number; the branch merged second renumbers its own at the rebase.


| ADR | Decision | Date | Status |
|-----|----------|------|--------|
| [001](001-one-repository-for-every-mod.md) | One repository for every maintained mod, each a native BepInEx plugin, shipped as one pack | 2026-12-19 | active |
| [002](002-platform-and-build.md) | C# on net6.0, BepInEx 6 be.788 from NuGet, game types found by name, no game file in the repository | 2026-12-19 | active |
| [003](003-check-and-static-analysis.md) | The check: one Python script, .NET analyzers as errors, ruff, unit tests | 2026-12-19 | active |
| [004](004-rewrite-from-behavior.md) | Rewrite a third-party mod from its behavior, never from its code | 2026-12-19 | active |
