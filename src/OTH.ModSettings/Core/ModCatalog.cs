using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

/// <summary>A mod as its loader gives it. A MelonLoader mod's id is its name.</summary>
internal sealed record LoadedMod(string Id, string Name, string? Version, string? Author, bool Disabled = false);

/// <summary>One line of the mods list, with its visible settings.</summary>
internal sealed record ModPage(string Id, string Name, string? Version, string? Author, bool Disabled, IReadOnlyList<Setting> Settings)
{
    /// <summary>For the Keys view, the mods whose keys it gathers: their pages hold the same settings.</summary>
    public IReadOnlyList<ModPage>? KeyOwners { get; init; }
}

/// <summary>Puts the loaded mods, their entries and the completing file together into the panel's list.</summary>
internal static class ModCatalog
{
    public const string KeysViewId = "*keys";

    /// <summary>
    /// The pages by name, disabled mods last. <paramref name="pluginEntries"/> are the BepInEx plugins' entries by GUID;
    /// <paramref name="categoryEntries"/> MelonLoader's, whose category no loader ties to a mod. A category nothing claims
    /// makes a page of its own.
    /// </summary>
    public static List<ModPage> Build(
        IReadOnlyList<LoadedMod> mods, IReadOnlyDictionary<string, IReadOnlyList<IEntry>> pluginEntries, IReadOnlyList<IEntry> categoryEntries,
        CompletingFile completing, Texts texts)
    {
        var pages = new List<ModPage>();
        ILookup<string, IEntry> byOwner = categoryEntries.ToLookup(entry => OwnerOf(entry.Category, mods, completing));
        foreach (LoadedMod mod in mods)
        {
            IEnumerable<IEntry> entries = pluginEntries.GetValueOrDefault(mod.Id, []).Concat(mod.Disabled ? [] : byOwner[mod.Id]);
            pages.Add(Page(mod, entries, completing, texts));
        }

        HashSet<string> owners = [.. mods.Where(mod => !mod.Disabled).Select(mod => mod.Id)];
        foreach (IGrouping<string, IEntry> group in byOwner.Where(group => !owners.Contains(group.Key)))
        {
            ModPage page = Page(new LoadedMod(group.Key, group.Key, null, null), group, completing, texts);
            if (page.Settings.Count > 0)
            {
                pages.Add(page);
            }
        }

        return [.. pages.OrderBy(page => page.Disabled).ThenBy(page => page.Name, StringComparer.OrdinalIgnoreCase)];
    }

    /// <summary>The Keys view, which gathers every mod's keys; null when no mod has any.</summary>
    public static ModPage? KeysView(IReadOnlyList<ModPage> pages, Texts texts)
    {
        List<ModPage> owners = [.. pages.Where(page => page.Settings.Any(setting => setting.IsKey))];
        return owners.Count == 0
            ? null
            : new ModPage(KeysViewId, texts.Keys, null, null, false, [.. owners.SelectMany(page => page.Settings).Where(setting => setting.IsKey)]) { KeyOwners = owners };
    }

    /// <summary>The completing file's settings that name no entry of a loaded mod: a mod renamed them.</summary>
    public static IEnumerable<string> Unmatched(IReadOnlyList<LoadedMod> mods, IEnumerable<IEntry> entries, CompletingFile completing)
    {
        HashSet<string> known = [.. entries.Select(entry => entry.Category + "/" + entry.Key)];
        return
            from mod in mods
            where !mod.Disabled
            let completed = completing.ByMatch(mod.Id)
            where completed is not null
            from id in completed.Settings.Keys
            where !known.Contains(id)
            select $"{mod.Name}: {id}";
    }

    private static string OwnerOf(string category, IReadOnlyList<LoadedMod> mods, CompletingFile completing) =>
        completing.OwnerOf(category)?.Match
        ?? mods.FirstOrDefault(mod => !mod.Disabled && Plain(mod.Name) == Plain(category))?.Id
        ?? category;

    // "Better Shadows" owns "BetterShadows".
    private static string Plain(string name) => new([.. name.Where(char.IsLetterOrDigit).Select(char.ToUpperInvariant)]);

    private static ModPage Page(LoadedMod mod, IEnumerable<IEntry> entries, CompletingFile completing, Texts texts)
    {
        CompletedMod? completed = completing.ByMatch(mod.Id);
        List<Setting> settings =
        [
            .. entries
                .Select(entry => new Setting(entry, completed?.Settings.GetValueOrDefault(entry.Category + "/" + entry.Key) ?? SettingFacts.None, texts))
                .Where(setting => !setting.Hidden),
        ];
        // The completing file's author wins: the DLLs name some authors otherwise than their pages.
        return new ModPage(mod.Id, completed?.Name ?? mod.Name, mod.Version, completed?.Author ?? mod.Author, mod.Disabled, settings);
    }
}
