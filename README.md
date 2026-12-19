# oth-mods

BepInEx 6 (IL2CPP) mods for Over the Hill, kept working across game updates. They ship together as one pack, so every player in a session runs the same set.

No mod is in the repository yet: see `docs/ROADMAP.md`.

## Build

```sh
dotnet build oth-mods.slnx -c Release
```

Each mod is `src/<Mod>/bin/Release/net6.0/<Mod>.dll`. The build needs no game file: the mods find the game's types by name at run time.

## License

MIT, see `LICENSE`.
