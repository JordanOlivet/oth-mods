using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx;
using Mono.Cecil;
using OTH.ModSettings.Core;

namespace OTH.ModSettings.Game;

/// <summary>The mods whose DLL is renamed <c>*_disabled</c>, read from their metadata without loading them.</summary>
internal static class DisabledMods
{
    public const string Suffix = "_disabled";

    public static List<LoadedMod> Read(Action<string> warn)
    {
        var mods = new List<LoadedMod>();
        string melons = Path.Combine(Paths.GameRootPath, "Mods");
        IEnumerable<string> files = Directory.EnumerateFiles(Paths.PluginPath, "*.dll" + Suffix, SearchOption.AllDirectories);
        if (Directory.Exists(melons))
        {
            files = files.Concat(Directory.EnumerateFiles(melons, "*.dll" + Suffix));
        }

        foreach (string file in files)
        {
            try
            {
                using ModuleDefinition module = ModuleDefinition.ReadModule(file);
                mods.AddRange(Named(module));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or BadImageFormatException)
            {
                warn($"{file} could not be read, it is not listed: {exception.Message}");
            }
        }

        return mods;
    }

    private static IEnumerable<LoadedMod> Named(ModuleDefinition module)
    {
        foreach (CustomAttribute melon in module.Assembly.CustomAttributes.Where(attribute => attribute.AttributeType.Name == "MelonInfoAttribute"))
        {
            // (type, name, version, author, link)
            string name = Argument(melon, 1) ?? module.Name;
            yield return new LoadedMod(name, name, Argument(melon, 2), Argument(melon, 3), Disabled: true);
        }

        foreach (CustomAttribute plugin in module.Types.SelectMany(type => type.CustomAttributes).Where(attribute => attribute.AttributeType.Name == "BepInPlugin"))
        {
            // (GUID, name, version)
            yield return new LoadedMod(Argument(plugin, 0) ?? module.Name, Argument(plugin, 1) ?? module.Name, Argument(plugin, 2), null, Disabled: true);
        }
    }

    private static string? Argument(CustomAttribute attribute, int index) =>
        index < attribute.ConstructorArguments.Count ? attribute.ConstructorArguments[index].Value as string : null;
}
