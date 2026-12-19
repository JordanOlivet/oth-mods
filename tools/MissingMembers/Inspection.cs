using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OthMods.MissingMembers;

/// <summary>One mod's result. <paramref name="Error"/> is set when the file could not be read as an assembly.</summary>
internal sealed record ModResult(string Path, IReadOnlyList<Finding> Missing, IReadOnlyList<string> NotChecked, string? Error);

/// <summary>Checks every installed mod of a game folder against the game's interop assemblies.</summary>
internal static class Inspection
{
    public static string InteropDirectory(string gameDirectory) => Path.Combine(gameDirectory, "BepInEx", "interop");

    /// <summary>
    /// The DLLs of BepInEx/plugins, at any depth, and of Mods (MelonLoader mods run through MelonBridge). A file
    /// disabled by renaming it to "*.dll_disabled" is left out: the check on the extension is exact on purpose.
    /// </summary>
    public static IReadOnlyList<string> ModFiles(string gameDirectory)
    {
        var folders = new[]
        {
            (Path: Path.Combine(gameDirectory, "BepInEx", "plugins"), Option: SearchOption.AllDirectories),
            (Path: Path.Combine(gameDirectory, "Mods"), Option: SearchOption.TopDirectoryOnly),
        };
        return folders
            .Where(f => Directory.Exists(f.Path))
            .SelectMany(f => Directory.EnumerateFiles(f.Path, "*", f.Option))
            .Where(p => string.Equals(Path.GetExtension(p), ".dll", StringComparison.OrdinalIgnoreCase))
            .Order(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<ModResult> Run(string gameDirectory)
    {
        string interop = InteropDirectory(gameDirectory);
        (GameIndex index, NameMapper mapper) = GameIndexReader.Read(interop);
        var names = new TypeNames(mapper);
        string[] searchDirectories =
        {
            Path.Combine(gameDirectory, "BepInEx", "core"),
            Path.Combine(gameDirectory, "MelonLoader", "net6"),
            interop,
        };
        var results = new List<ModResult>();
        foreach (string path in ModFiles(gameDirectory))
        {
            string shown = Path.GetRelativePath(gameDirectory, path).Replace('\\', '/');
            try
            {
                ModScan scan = ModScanner.Scan(path, names, name => index.HasType(name, null), searchDirectories);
                results.Add(new ModResult(shown, Checker.Check(index, scan.References), scan.NotChecked, null));
            }
            catch (BadImageFormatException error)
            {
                results.Add(new ModResult(shown, Array.Empty<Finding>(), Array.Empty<string>(), $"not a .NET assembly ({error.Message})"));
            }
            catch (IOException error)
            {
                results.Add(new ModResult(shown, Array.Empty<Finding>(), Array.Empty<string>(), $"cannot be read ({error.Message})"));
            }
        }
        return results;
    }
}
