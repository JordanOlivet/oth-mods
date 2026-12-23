using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

/// <summary>
/// The settings the player marked, kept as one text (ADR-026): "mod/category/key" for each, separated by semicolons. One
/// whose mod is off or gone stays, for the day the mod is back.
/// </summary>
internal sealed class Favorites
{
    private const char Separator = ';';

    // In the order they were marked, so the file changes only where the player changed it.
    private readonly List<string> ids;

    private Favorites(List<string> ids) => this.ids = ids;

    public int Count => ids.Count;

    public static Favorites Parse(string? text) =>
        new([.. (text ?? "").Split(Separator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(Unescape).Distinct()]);

    public bool Contains(ModPage mod, Setting setting) => ids.Contains(IdOf(mod, setting));

    /// <summary>Marks the setting, or takes its mark off.</summary>
    public void Toggle(ModPage mod, Setting setting)
    {
        string id = IdOf(mod, setting);
        if (!ids.Remove(id))
        {
            ids.Add(id);
        }
    }

    public override string ToString() => string.Join(Separator, ids.Select(Escape));

    private static string IdOf(ModPage mod, Setting setting) => mod.Id + "/" + setting.Id;

    private static string Escape(string id) => id.Replace("%", "%25", StringComparison.Ordinal).Replace(";", "%3B", StringComparison.Ordinal);

    private static string Unescape(string id) => id.Replace("%3B", ";", StringComparison.Ordinal).Replace("%25", "%", StringComparison.Ordinal);
}
