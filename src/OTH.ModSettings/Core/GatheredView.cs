using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

/// <summary>The lines above the mods, each a gathering of settings of every mod.</summary>
internal enum ViewKind
{
    /// <summary>The settings whose names hold what the player typed.</summary>
    Search,

    /// <summary>The settings the player marked.</summary>
    Favorites,

    /// <summary>The settings that differ from their default, keys and advanced ones included.</summary>
    Modified,
    Keys,
}

/// <summary>What a view shows: the settings of those pages that <paramref name="Keeps"/> retains, asked again each time.</summary>
internal sealed record GatheredView(ViewKind Kind, IReadOnlyList<ModPage> Pages, Func<ModPage, Setting, bool> Keeps)
{
    /// <summary>The settings retained now, by the mod they are of; a mod without any is left out.</summary>
    public IEnumerable<(ModPage Owner, List<Setting> Settings)> Gather() =>
        Pages.Select(page => (page, page.Settings.Where(setting => Keeps(page, setting)).ToList())).Where(gathered => gathered.Item2.Count > 0);

    /// <summary>The views above those mods. The Keys view is absent when no mod has a key.</summary>
    public static List<ModPage> Above(IReadOnlyList<ModPage> pages, Favorites favorites, Func<ModPage, Setting, bool> found, Texts texts)
    {
        List<ModPage> views =
        [
            Page(ViewKind.Search, texts.Search, found),
            Page(ViewKind.Favorites, texts.Favorites, favorites.Contains),
            Page(ViewKind.Modified, texts.Modified, (_, setting) => !setting.IsDefault && setting.Kind != SettingKind.ReadOnly),
            Page(ViewKind.Keys, texts.Keys, (_, setting) => setting.IsKey),
        ];
        return [.. views.Where(view => view.View!.Kind != ViewKind.Keys || view.HasSettings)];

        // No loader gives a mod an id that starts so.
        ModPage Page(ViewKind kind, string name, Func<ModPage, Setting, bool> keeps) =>
            new("*" + kind, name, null, null, false, []) { View = new GatheredView(kind, pages, keeps) };
    }
}
