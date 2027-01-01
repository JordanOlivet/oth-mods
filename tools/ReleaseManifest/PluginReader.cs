using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Mono.Cecil;

namespace OthMods.ReleaseManifest;

/// <summary>What a DLL tells BepInEx of its plugin, and the name of its assembly.</summary>
internal sealed record PluginInfo(string Id, string Name, string Version, string Assembly);

internal static partial class PluginReader
{
    /// <returns>The DLL's plugin, or null when it holds none.</returns>
    public static PluginInfo? Read(string file, byte[] dll)
    {
        AssemblyDefinition assembly;
        try
        {
            assembly = AssemblyDefinition.ReadAssembly(new MemoryStream(dll));
        }
        catch (BadImageFormatException)
        {
            throw new ReleaseException($"{file} is not a .NET assembly");
        }
        using (assembly)
        {
            CustomAttribute[] plugins = assembly.MainModule.GetTypes()
                .SelectMany(type => type.CustomAttributes)
                .Where(attribute => attribute.AttributeType.FullName == "BepInEx.BepInPlugin")
                .ToArray();
            if (plugins.Length == 0)
                return null;
            if (plugins.Length > 1)
                throw new ReleaseException($"{file} holds {plugins.Length} plugins; an entry of the manifest describes one");
            string[] facts = plugins[0].ConstructorArguments.Select(argument => (string)argument.Value).ToArray();
            var plugin = new PluginInfo(facts[0], facts[1], facts[2], assembly.Name.Name);
            CheckVersions(file, plugin.Version, FileVersion(assembly));
            return plugin;
        }
    }

    private static string? FileVersion(AssemblyDefinition assembly) =>
        assembly.CustomAttributes
            .FirstOrDefault(attribute => attribute.AttributeType.FullName == "System.Reflection.AssemblyFileVersionAttribute")
            ?.ConstructorArguments[0].Value as string;

    // The manifest gives the plugin's version and the launcher reads the file's on the player's machine: when they
    // differ, it offers the same update for ever.
    private static void CheckVersions(string file, string plugin, string? fileVersion)
    {
        if (!ThreeNumbers().IsMatch(plugin))
            throw new ReleaseException($"{file}: its plugin version, {plugin}, is not three numbers such as 1.2.3");
        if (fileVersion != plugin + ".0")
            throw new ReleaseException($"{file}: its plugin version is {plugin} and its file version {fileVersion ?? "absent"}; the .csproj and Plugin.cs must agree");
    }

    // Semantic versioning's own form, without a leading zero: a strict parser refuses anything else.
    [GeneratedRegex(@"^(0|[1-9][0-9]*)(\.(0|[1-9][0-9]*)){2}\z")]
    private static partial Regex ThreeNumbers();
}
