# ADR-028 — A manifest.json in each release, one per repository

**Date**: 2027-01-01 · **Status**: accepted · **Amends**: ADR-009 (what a release carries)

The launcher (R-30) shows the installed and the latest version of each of our mods and of MelonBridge, and offers the updates. GitHub gives the SHA-256 of a release's files, but neither the version of each DLL nor the BepInEx build the set was tested on. A launcher on a player's machine reads what we publish for years, so the format is a contract.

## Decision

- Every release carries a `manifest.json` that describes the whole set, unchanged mods included. The launcher reads it at `https://github.com/<owner>/<repository>/releases/latest/download/manifest.json`, so a release without it, or with a part of the set, breaks the launcher.
- One manifest per repository, in the same format: oth-mods for its mods, MelonBridge for itself. MelonBridge's versions then follow its own releases, and one address that does not answer leaves the other usable.
- The format, schema 1:

```json
{
  "schema": 1,
  "release": "v0.3.0",
  "bepinex": {
    "version": "6.0.0-be.794",
    "windows": { "url": "https://...", "sha256": "...", "size": 40460870 },
    "linux": { "url": "https://...", "sha256": "...", "size": 39257723 }
  },
  "mods": [
    {
      "id": "...",
      "name": "Mod Settings",
      "version": "0.2.0",
      "path": "BepInEx/plugins/OTH.ModSettings.dll",
      "url": "https://...",
      "sha256": "...",
      "size": 206848
    }
  ]
}
```

- `id`, `name` and `version` are those of the DLL's `[BepInPlugin]`. A version is three numbers, without a leading zero.
- `path` is the file, from the game folder, whose file version is the version installed. It answers for a DLL of any release, the ones before the manifest included. A file absent there can be a mod the player turned off: OTH.ModSettings renames its DLL to `<name>_disabled`, which the launcher has to look for before it says a mod is not installed.
- `url` is the download, and `sha256` and `size` are those of the download. A `.zip` is extracted over the game folder; anything else is the file at `path`.
- `bepinex` is the tested build (ADR-027), `windows` serving Proton too. Only oth-mods' manifest has it, so the build is written in one place, `release/bepinex.json`.
- A reader ignores a field it does not know, and refuses a `schema` it does not know by asking for its own update. A field is added without changing `schema`; renaming one, removing one or changing its meaning changes it.
- A version names one file for ever: a mod that did not change ships the file of the release before, and a DLL built again gets a new version. The launcher compares versions, and would not see the difference.
- No signature. HTTPS to GitHub protects the download, and the SHA-256 finds a damaged file.
- `tools/ReleaseManifest` writes the file from the folder of the files to publish, on the developer's machine, where the release is built (ADR-012). It refuses what would mislead the launcher: a plugin version that is not the file version, a DLL without a plugin or under another name than its assembly's, the test mod, a mod twice, a BepInEx zip that is not at its address with its SHA-256.
- It also compares the set with the files of the latest published release, which it downloads: a mod left out, an older version, or a file changed under the same version is refused. It reads the files and not the manifest, since the releases up to v0.2.1 have none.

## Rejected alternatives

- MelonBridge as an entry of oth-mods' manifest: its new versions would wait for a release here, for a set tested together that our mods do not need, since they run without it.
- A signature, as the [Salochi Launcher](https://github.com/Salochi/oth-salochi-launcher)'s (ECDSA, a private key on its author's machine): it protects players from a stolen GitHub account, at the price of a key to keep and never lose, for two players. R-30.4 may bring a key for the launcher's own update, and a signature file can then be added beside the manifest.
- Reading GitHub's API and each DLL's version after its download: the launcher would download every mod to learn that nothing changed, and the API limits the requests without an account.
- The launcher's own version in this file: R-30.4 decides where it goes. Salochi keeps it in a separate file whose format never changes, so a launcher too old for the manifest still finds its update.
