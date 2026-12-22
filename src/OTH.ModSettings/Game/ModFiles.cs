using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using BepInEx.Logging;
using Mono.Cecil;
using OTH.ModSettings.Core;

namespace OTH.ModSettings.Game;

/// <summary>
/// The DLLs of the mods: finds the one of each loaded mod, and lists the mods of the disabled ones, from their metadata,
/// without loading them. A DLL is known by its path without the suffix, whatever its name is now.
/// </summary>
internal sealed class ModFiles(ManualLogSource log, WarnOnce warnings)
{
    private const int HardDependency = 1;

    // Read once: only a restart changes what a DLL holds for the panel. Null when it could not be read.
    private readonly Dictionary<string, Dll?> read = new(StringComparer.OrdinalIgnoreCase);

    // The mods this start did not load: they stay listed once turned on.
    private readonly HashSet<string> disabled = new(StringComparer.OrdinalIgnoreCase);

    // By assembly name. MelonBridge loads the mods from memory, so they do not know their file.
    private Dictionary<string, string>? melonPaths;

    private static string MelonFolder => Path.Combine(Paths.GameRootPath, "Mods");

    /// <summary>The loaded mods with their DLL and what they need, then the mods of the disabled DLLs.</summary>
    public List<LoadedMod> Complete(IReadOnlyList<LoadedMod> loaded, IReadOnlyDictionary<string, string> pluginPaths)
    {
        melonPaths ??= FindMelons();
        var files = new Dictionary<string, ModFile>(StringComparer.OrdinalIgnoreCase);
        var mods = new List<LoadedMod>();
        foreach (LoadedMod mod in loaded)
        {
            string? path = pluginPaths.GetValueOrDefault(mod.Id) ?? (mod.Assembly is null ? null : melonPaths.GetValueOrDefault(mod.Assembly));
            if (path is null || Read(path) is not { } dll)
            {
                warnings.Warn($"The DLL of {mod.Name} was not found or read: it cannot be turned off from the panel");
                mods.Add(mod);
                continue;
            }

            mods.Add(mod with { Assembly = dll.Assembly, File = FileAt(path), Needs = dll.Mods.FirstOrDefault(other => other.Id == mod.Id)?.Needs ?? [] });
        }

        disabled.UnionWith(Disabled().Where(path => !files.ContainsKey(path)));
        foreach (string path in disabled.Where(path => File.Exists(path) || File.Exists(path + ModFile.Suffix)).OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            if (Read(path) is { } dll)
            {
                mods.AddRange(dll.Mods.Select(mod => mod with { File = FileAt(path) }));
            }
        }

        return mods;

        // One object per DLL: the mods it holds turn on and off together.
        ModFile FileAt(string path) => files.TryGetValue(path, out ModFile? file) ? file : files[path] = new ModFile(path, log);
    }

    private static IEnumerable<string> Disabled()
    {
        IEnumerable<string> files = Directory.EnumerateFiles(Paths.PluginPath, "*.dll" + ModFile.Suffix, SearchOption.AllDirectories);
        if (Directory.Exists(MelonFolder))
        {
            files = files.Concat(Directory.EnumerateFiles(MelonFolder, "*.dll" + ModFile.Suffix));
        }

        return files.Select(file => file[..^ModFile.Suffix.Length]);
    }

    private Dictionary<string, string> FindMelons()
    {
        var paths = new Dictionary<string, string>();
        if (Directory.Exists(MelonFolder))
        {
            foreach (string path in Directory.EnumerateFiles(MelonFolder, "*.dll"))
            {
                if (Read(path) is { } dll)
                {
                    paths.TryAdd(dll.Assembly, path);
                }
            }
        }

        return paths;
    }

    private Dll? Read(string path)
    {
        if (read.TryGetValue(path, out Dll? known))
        {
            return known;
        }

        string file = File.Exists(path) ? path : path + ModFile.Suffix;
        try
        {
            // The flags of a dependency are an enumeration of BepInEx: Cecil opens its assembly to read them.
            using var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Paths.BepInExAssemblyDirectory);
            using ModuleDefinition module = ModuleDefinition.ReadModule(file, new ReaderParameters { AssemblyResolver = resolver });
            string assembly = module.Assembly.Name.Name;
            return read[path] = new Dll(assembly, [.. Named(module).Select(mod => mod with { Assembly = assembly, Disabled = true })]);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or BadImageFormatException)
        {
            warnings.Warn($"{file} could not be read: {exception.Message}");
            return read[path] = null;
        }
    }

    private static IEnumerable<LoadedMod> Named(ModuleDefinition module)
    {
        foreach (CustomAttribute melon in module.Assembly.CustomAttributes.Where(attribute => attribute.AttributeType.Name == "MelonInfoAttribute"))
        {
            // (type, name, version, author, link)
            string name = Argument(melon, 1) ?? module.Name;
            yield return new LoadedMod(name, name, Argument(melon, 2), Argument(melon, 3)) { Needs = References(module) };
        }

        foreach (TypeDefinition type in module.Types)
        {
            foreach (CustomAttribute plugin in type.CustomAttributes.Where(attribute => attribute.AttributeType.Name == "BepInPlugin"))
            {
                // (GUID, name, version)
                yield return new LoadedMod(Argument(plugin, 0) ?? module.Name, Argument(plugin, 1) ?? module.Name, Argument(plugin, 2), null)
                {
                    Needs = Dependencies(type),
                };
            }
        }
    }

    // (GUID, flags), or (GUID, version range), which is always a hard one.
    private static List<string> Dependencies(TypeDefinition plugin) =>
    [
        .. from attribute in plugin.CustomAttributes
           where attribute.AttributeType.Name == "BepInDependency"
           where attribute.ConstructorArguments.Count < 2 || attribute.ConstructorArguments[1].Value is not int flags || (flags & HardDependency) != 0
           let id = Argument(attribute, 0)
           where id is not null
           select id,
    ];

    // MelonLoader has no declared dependency but the optional ones: a mod needs the assemblies it refers to.
    private static List<string> References(ModuleDefinition module)
    {
        IEnumerable<string?> optional =
            from attribute in module.Assembly.CustomAttributes
            where attribute.AttributeType.Name == "MelonOptionalDependenciesAttribute"
            from argument in attribute.ConstructorArguments
            from name in argument.Value as CustomAttributeArgument[] ?? []
            select name.Value as string;
        return [.. module.AssemblyReferences.Select(reference => reference.Name).Except(optional).OfType<string>()];
    }

    private static string? Argument(CustomAttribute attribute, int index) =>
        index < attribute.ConstructorArguments.Count ? attribute.ConstructorArguments[index].Value as string : null;

    private sealed record Dll(string Assembly, IReadOnlyList<LoadedMod> Mods);
}
