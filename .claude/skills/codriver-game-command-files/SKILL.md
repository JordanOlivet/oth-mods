---
name: codriver-game-command-files
description: Use when driving the game with OTH.CoDriver command files.
category: testing
---

# Drive the running game with OTH.CoDriver command files

An in-game check is a command file in `tests/e2e/<step>.cmd`, sent with `uv run tools/codriver.py tests/e2e/<step>.cmd` while the game runs. Its JSON replies and its captures are the evidence; read them yourself before you report.

1. Before sending, the game runs with the test mod installed (`BepInEx/plugins/OTH.CoDriver.dll`) and the user has brought it to the step's start point (the main menu for a first step). Ask for a go word such as "prêt" and send only after it. The mod takes a file within 10 s; an untaken file is deleted and codriver exits 2.
2. Name the file after its step (`e3-codriver-base.cmd`) and open it with a comment line stating the step and what to expect. Commit it with the step.
3. Read the exit code: 0 all replies ok, 1 a failed reply or a timeout (120 s default, `--timeout N` for longer), 2 the game never took the file. On 2, check the game is running with the mod before anything else.
4. Commands: `state` (scene, fps, `merchant` menu state, `codriver` timing), `ui <object name>` (one object's fields and screen rectangle), `screenshot <name>` (PNG in `<game>/BepInEx/codriver/shots/`), `wait seconds <s>`, `wait until [timeout] <path> <value>`.
5. `wait until` paths: a path through the `state` reply has no `state.` prefix (`merchant.open true`); otherwise use `ui.<object name>.<field>`, split at the last dot so object names keep their dots. Fields are `exists`, `active`, `text`. Two numeric texts compare by value.
6. Get the object name for `ui` from a `state` reply first (`merchant.context`). Put a deliberate missing name (`ui OTH.NoSuchObject`) in a negative check, not a real one.
7. A wait polls at most every 0.1 s and a capture fails after 10 s: a timeout is a failed step, not a retry with a longer file.
8. Report what the replies and captures show, and mark each expected point not seen as "not verified" with the reason. Hand the user the play part with the playtest-handoff format.
