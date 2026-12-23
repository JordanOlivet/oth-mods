using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

/// <summary>Makes the lines of the settings list out of what the mods list has selected.</summary>
internal static class RowBuilder
{
    /// <summary>The lines of a page; <paramref name="unfolded"/> when its advanced settings show.</summary>
    public static List<Row> Build(ModPage page, Texts texts, bool unfolded)
    {
        var rows = new List<Row>();
        if (page.KeyOwners is { } owners)
        {
            AddKeys(rows, owners, texts);
            return rows;
        }

        if (page.File is not null)
        {
            rows.Add(new Row(RowKind.Switch, texts.ModEnabled, null, page));
        }

        AddSettings(rows, page.Settings.Where(setting => !setting.Advanced), page.Settings, texts);
        List<Setting> advanced = [.. page.Settings.Where(setting => setting.Advanced)];
        if (advanced.Count > 0)
        {
            rows.Add(new Row(RowKind.AdvancedFold, (unfolded ? "- " : "+ ") + texts.Advanced + $" ({advanced.Count})"));
            if (unfolded)
            {
                rows.AddRange(advanced.Select(setting => new Row(RowKind.Setting, setting.Name, setting)));
            }
        }

        return rows;
    }

    /// <summary>What finds a line again once the list is made anew.</summary>
    public static string IdOf(Row row) => row.Owner?.Id + "/" + (row.Setting?.Id ?? row.Kind.ToString());

    // The advanced keys too: a key is looked for here because it does something unexpected.
    private static void AddKeys(List<Row> rows, IReadOnlyList<ModPage> owners, Texts texts)
    {
        foreach (ModPage owner in owners)
        {
            List<Setting> keys = [.. owner.Settings.Where(setting => setting.IsKey)];
            rows.Add(new Row(RowKind.Heading, owner.Name));
            rows.AddRange(keys.Select(setting => new Row(RowKind.Setting, setting.Name, setting, owner)));
            if (keys.Count > 1)
            {
                rows.Add(new Row(RowKind.KeysReset, texts.ResetKeys, null, owner));
            }
        }
    }

    // The sections get their titles when the mod has more than one, in the order the mod declared them.
    private static void AddSettings(List<Row> rows, IEnumerable<Setting> shown, IReadOnlyList<Setting> all, Texts texts)
    {
        List<IGrouping<string, Setting>> sections = [.. shown.GroupBy(setting => setting.Category)];
        foreach (IGrouping<string, Setting> section in sections)
        {
            if (sections.Count > 1)
            {
                string? french = texts.French ? all.FirstOrDefault(setting => setting.Category == section.Key && setting.SectionFr is not null)?.SectionFr : null;
                rows.Add(new Row(RowKind.Heading, french ?? Setting.Humanize(section.Key)));
            }

            rows.AddRange(section.Select(setting => new Row(RowKind.Setting, setting.Name, setting)));
        }
    }
}
