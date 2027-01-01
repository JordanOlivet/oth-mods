using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;

namespace OthMods.ReleaseManifest;

/// <summary>Describes the files of a folder, which are the files the release will carry.</summary>
internal static partial class ManifestBuilder
{
    // Development only, never shipped (ADR-011).
    private const string TestMod = "OTH.CoDriver.dll";
    private const string Plugins = "BepInEx/plugins/";

    /// <param name="repository">The GitHub repository, owner/name.</param>
    /// <param name="tag">The release's tag, such as v0.3.0.</param>
    public static Manifest Build(string repository, string tag, string folder, BepInExBuild? bepInEx)
    {
        if (!TagForm().IsMatch(tag))
            throw new ReleaseException($"the tag {tag} is not of the form v1.2.3");
        if (Directory.GetDirectories(folder).FirstOrDefault() is { } inner)
            throw new ReleaseException($"{inner} is a folder, and a release holds files only");
        ModEntry[] mods = Directory.GetFiles(folder)
            .Where(file => Path.GetFileName(file) != Manifest.FileName)
            .Order(StringComparer.Ordinal)
            .Select(file => Describe($"https://github.com/{repository}/releases/download/{tag}/", Path.GetFileName(file), File.ReadAllBytes(file)))
            .ToArray();
        if (mods.Length == 0)
            throw new ReleaseException($"{folder} holds no file to publish");
        if (mods.GroupBy(mod => mod.Id).FirstOrDefault(group => group.Count() > 1) is { } twice)
            throw new ReleaseException($"{twice.Key} is in {string.Join(" and ", twice.Select(mod => mod.Url))}");
        return new Manifest(Manifest.CurrentSchema, tag, bepInEx, mods);
    }

    /// <param name="address">Where the file is downloaded from, its name left out.</param>
    public static ModEntry Describe(string address, string name, byte[] content)
    {
        if (name == TestMod)
            throw new ReleaseException($"{name} is the test mod, which no release ships");
        // GitHub renames an asset whose name holds anything else, and the address would be wrong.
        if (!AssetName().IsMatch(name))
            throw new ReleaseException($"{name}: a file to publish is named with letters, digits, '.', '_' and '-' only");
        (string path, PluginInfo plugin) = Path.GetExtension(name) switch
        {
            ".dll" => PluginOfDll(name, content),
            ".zip" => PluginOfZip(name, content),
            _ => throw new ReleaseException($"{name} is neither a .dll nor a .zip"),
        };
        return new ModEntry(plugin.Id, plugin.Name, plugin.Version, path, address + name, Hash.Of(content), content.Length);
    }

    /// <summary>
    /// Refuses a set the players of <paramref name="latest"/> could not update to: the launcher compares versions, so
    /// it would never offer them a file that changed without its version.
    /// </summary>
    public static void CheckFollows(IReadOnlyList<ModEntry> latest, IReadOnlyList<ModEntry> mods)
    {
        foreach (ModEntry old in latest)
        {
            ModEntry mod = mods.FirstOrDefault(candidate => candidate.Id == old.Id)
                ?? throw new ReleaseException($"{old.Name} is in the latest release and not in this one; a release carries the whole set");
            int order = Version.Parse(mod.Version).CompareTo(Version.Parse(old.Version));
            if (order < 0)
                throw new ReleaseException($"{mod.Name} {mod.Version} is older than the latest release's, {old.Version}");
            if (order == 0 && mod.Sha256 != old.Sha256)
                throw new ReleaseException($"{mod.Name} {mod.Version} is not the file published under that version: publish {old.Url} again, or give it a new version");
        }
    }

    private static (string Path, PluginInfo Plugin) PluginOfDll(string name, byte[] content)
    {
        PluginInfo plugin = PluginReader.Read(name, content)
            ?? throw new ReleaseException($"{name} holds no BepInEx plugin; was it built without the game folder?");
        // A file renamed by a browser, "OTH.Horn(1).dll", would be installed beside the one it updates.
        if (name != plugin.Assembly + ".dll")
            throw new ReleaseException($"{name} is the assembly {plugin.Assembly}: name it {plugin.Assembly}.dll");
        return (Plugins + name, plugin);
    }

    private static (string Path, PluginInfo Plugin) PluginOfZip(string name, byte[] content)
    {
        var found = new List<(string Path, PluginInfo Plugin)>();
        try
        {
            using var zip = new ZipArchive(new MemoryStream(content));
            foreach (ZipArchiveEntry entry in zip.Entries.Where(entry => entry.FullName.EndsWith(".dll", StringComparison.Ordinal)))
            {
                using Stream stream = entry.Open();
                using var dll = new MemoryStream();
                stream.CopyTo(dll);
                if (PluginReader.Read($"{name}, {entry.FullName}", dll.ToArray()) is { } plugin)
                    found.Add((entry.FullName, plugin));
            }
        }
        catch (InvalidDataException error)
        {
            throw new ReleaseException($"{name} is not a readable zip: {error.Message}");
        }
        if (found.Count != 1)
            throw new ReleaseException($"{name} holds {found.Count} BepInEx plugins; an entry of the manifest describes one");
        if (!found[0].Path.StartsWith(Plugins, StringComparison.Ordinal))
            throw new ReleaseException($"{name} is extracted over the game folder, and its plugin is at {found[0].Path}, outside {Plugins}");
        return found[0];
    }

    [GeneratedRegex(@"^v[0-9]+\.[0-9]+\.[0-9]+\z")]
    private static partial Regex TagForm();

    [GeneratedRegex(@"^[A-Za-z0-9._-]+\z")]
    private static partial Regex AssetName();
}
