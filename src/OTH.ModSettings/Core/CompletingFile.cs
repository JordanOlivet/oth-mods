using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace OTH.ModSettings.Core;

/// <summary>What the completing file says of one mod (ADR-021).</summary>
internal sealed record CompletedMod
{
    /// <summary>The BepInEx plugin's GUID, the MelonLoader mod's name, or a name of ours for a group no mod owns.</summary>
    public string Match { get; init; } = "";

    public string? Name { get; init; }

    public string? Author { get; init; }

    /// <summary>The MelonLoader categories the mod owns.</summary>
    public IReadOnlyList<string> Categories { get; init; } = [];

    /// <summary>The facts of its settings, by "category/key".</summary>
    public IReadOnlyDictionary<string, SettingFacts> Settings { get; init; } = new Dictionary<string, SettingFacts>();
}

/// <summary>The file of ours that completes what the other mods declare, embedded in the DLL (ADR-021).</summary>
internal sealed class CompletingFile
{
    private const string ResourceName = "mods.json";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        ReadCommentHandling = JsonCommentHandling.Skip,
    };

    private readonly Dictionary<string, CompletedMod> byMatch;
    private readonly Dictionary<string, CompletedMod> byCategory;

    private CompletingFile(IReadOnlyList<CompletedMod> mods)
    {
        Mods = mods;
        byMatch = mods.ToDictionary(mod => mod.Match, StringComparer.OrdinalIgnoreCase);
        byCategory = mods.SelectMany(mod => mod.Categories, (mod, category) => (mod, category)).ToDictionary(pair => pair.category, pair => pair.mod);
    }

    public IReadOnlyList<CompletedMod> Mods { get; }

    public static CompletingFile Embedded()
    {
        using Stream stream = typeof(CompletingFile).Assembly.GetManifestResourceStream(ResourceName)
            ?? throw new InvalidOperationException($"the DLL holds no {ResourceName}");
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    public static CompletingFile Parse(string json) =>
        new(JsonSerializer.Deserialize<List<CompletedMod>>(json, Options) ?? throw new JsonException("the completing file is empty"));

    public CompletedMod? ByMatch(string match) => byMatch.GetValueOrDefault(match);

    public CompletedMod? OwnerOf(string category) => byCategory.GetValueOrDefault(category);
}
