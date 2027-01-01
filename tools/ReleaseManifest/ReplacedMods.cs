using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace OthMods.ReleaseManifest;

/// <summary>A third-party mod one of ours takes the place of: the two must not run together (ADR-029).</summary>
/// <param name="Path">Its DLL, from the game folder.</param>
internal sealed record ReplacedMod(
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("path")] string Path);

/// <summary>release/replaced-mods.json: by the id of our mod, the mods it replaces.</summary>
internal static partial class ReplacedMods
{
    private static readonly JsonSerializerOptions Strict = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        // The last of two blocks for one mod would win over the first without a word.
        AllowDuplicateProperties = false,
    };

    public static IReadOnlyDictionary<string, ReplacedMod[]> Parse(string json)
    {
        Dictionary<string, ReplacedMod[]> replaced;
        try
        {
            replaced = JsonSerializer.Deserialize<Dictionary<string, ReplacedMod[]>>(json, Strict) ?? throw new ReleaseException("the file of the replaced mods is empty");
        }
        catch (JsonException error)
        {
            throw new ReleaseException($"the file of the replaced mods cannot be read: {error.Message}");
        }
        // The nullable annotations do not reach inside a collection.
        if (replaced.FirstOrDefault(mod => mod.Value is null || mod.Value.Any(other => other is null || string.IsNullOrWhiteSpace(other.Name))) is { Key: { } unnamed })
            throw new ReleaseException($"the file of the replaced mods has a mod without a name for {unnamed}");
        // The launcher renames the file at this path, on every player's machine.
        if (replaced.Values.SelectMany(mods => mods).FirstOrDefault(mod => !ModPath().IsMatch(mod.Path)) is { } wrong)
            throw new ReleaseException($"{wrong.Name} is replaced at \"{wrong.Path}\", which is not a DLL of Mods/ or BepInEx/plugins/");
        return replaced;
    }

    /// <summary>Each mod with what it replaces. An id no mod of the release has is a mistyped one.</summary>
    public static IReadOnlyList<ModEntry> AddTo(IReadOnlyList<ModEntry> mods, IReadOnlyDictionary<string, ReplacedMod[]> replaced)
    {
        if (replaced.Keys.FirstOrDefault(id => mods.All(mod => mod.Id != id)) is { } unknown)
            throw new ReleaseException($"the file of the replaced mods names {unknown}, which this release does not carry");
        if (replaced.Values.SelectMany(others => others).FirstOrDefault(other => mods.Any(mod => mod.Path == other.Path)) is { } own)
            throw new ReleaseException($"{own.Name} at {own.Path} is a mod of this release, and the launcher would turn it off");
        return mods.Select(mod => replaced.TryGetValue(mod.Id, out ReplacedMod[]? others) ? mod with { Replaces = others } : mod).ToArray();
    }

    [GeneratedRegex(@"^(Mods|BepInEx/plugins)(/[A-Za-z0-9_-][A-Za-z0-9 ._-]*)+\.dll\z")]
    private static partial Regex ModPath();
}
