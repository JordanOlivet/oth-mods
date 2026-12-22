using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

/// <summary>What the player asks of the panel, whatever the device.</summary>
internal enum PanelAction
{
    Up,
    Down,
    Left,
    Right,
    Accept,
    Back,
    PreviousMod,
    NextMod,
}

internal enum PanelColumn
{
    Mods,
    Settings,
}

internal enum RowKind
{
    /// <summary>A section's title, never selected.</summary>
    Heading,
    Setting,

    /// <summary>Folds or unfolds the advanced settings.</summary>
    AdvancedFold,
}

/// <summary>One line of the settings list.</summary>
internal sealed record Row(RowKind Kind, string Text, Setting? Setting = null)
{
    public bool Selectable => Kind != RowKind.Heading;
}

/// <summary>What an action did, for the caller to act on.</summary>
internal readonly record struct PanelEffect(bool Redraw, bool Close = false, Setting? Changed = null);

/// <summary>
/// Where the player is in the panel and what each action does there (the plan's "Controls"). It outlives the panel's
/// closing: the panel opens again on the last mod and setting.
/// </summary>
internal sealed class PanelState
{
    // The selected row of each mod visited, by the mod's id.
    private readonly Dictionary<string, string> selectedRows = [];
    private readonly HashSet<string> unfolded = [];
    private string? modId;
    private Texts texts = new(Language.English);

    public IReadOnlyList<ModPage> Mods { get; private set; } = [];

    public PanelColumn Column { get; private set; }

    public int ModIndex { get; private set; }

    public IReadOnlyList<Row> Rows { get; private set; } = [];

    /// <summary>The selected row of the settings list, -1 when the mod has none.</summary>
    public int RowIndex { get; private set; } = -1;

    public ModPage? Mod => ModIndex < Mods.Count ? Mods[ModIndex] : null;

    public Row? SelectedRow => RowIndex >= 0 ? Rows[RowIndex] : null;

    /// <summary>The panel opens on this list, where the player left it when that mod and setting are still there.</summary>
    public void Open(IReadOnlyList<ModPage> mods, Texts panelTexts)
    {
        texts = panelTexts;
        Mods = mods;
        int known = mods.ToList().FindIndex(mod => mod.Id == modId);
        SelectMod(Math.Max(0, known));
        if (known < 0 || RowIndex < 0)
        {
            Column = PanelColumn.Mods;
        }
    }

    public PanelEffect Apply(PanelAction action) => Column == PanelColumn.Mods ? InMods(action) : InSettings(action);

    private PanelEffect InMods(PanelAction action)
    {
        switch (action)
        {
            case PanelAction.Up:
                return new PanelEffect(SelectMod(ModIndex - 1));
            case PanelAction.Down:
                return new PanelEffect(SelectMod(ModIndex + 1));
            case PanelAction.Right or PanelAction.Accept when RowIndex >= 0:
                Column = PanelColumn.Settings;
                return new PanelEffect(true);
            case PanelAction.Back:
                return new PanelEffect(false, Close: true);
            default:
                return default;
        }
    }

    private PanelEffect InSettings(PanelAction action)
    {
        switch (action)
        {
            case PanelAction.Up:
                return new PanelEffect(MoveRow(-1));
            case PanelAction.Down:
                return new PanelEffect(MoveRow(1));
            case PanelAction.Back:
                Column = PanelColumn.Mods;
                return new PanelEffect(true);
            case PanelAction.PreviousMod:
                return new PanelEffect(NextModWithSettings(-1));
            case PanelAction.NextMod:
                return new PanelEffect(NextModWithSettings(1));
        }

        Row row = SelectedRow!;
        if (row.Kind == RowKind.AdvancedFold)
        {
            return new PanelEffect(Fold(action));
        }

        Setting setting = row.Setting!;
        bool changed = action switch
        {
            PanelAction.Left => setting.Move(-1),
            PanelAction.Right => setting.Move(1),
            PanelAction.Accept => setting.Press(),
            _ => false,
        };
        return changed ? new PanelEffect(true, Changed: setting) : default;
    }

    private bool SelectMod(int index)
    {
        if (index < 0 || index >= Mods.Count)
        {
            return false;
        }

        ModIndex = index;
        modId = Mods[index].Id;
        BuildRows();
        return true;
    }

    // A mod without a setting has no row to stay on: it is passed over.
    private bool NextModWithSettings(int direction)
    {
        for (int index = ModIndex + direction; index >= 0 && index < Mods.Count; index += direction)
        {
            if (Mods[index].Settings.Count > 0)
            {
                return SelectMod(index);
            }
        }

        return false;
    }

    private bool MoveRow(int direction)
    {
        for (int index = RowIndex + direction; index >= 0 && index < Rows.Count; index += direction)
        {
            if (Rows[index].Selectable)
            {
                SelectRow(index);
                return true;
            }
        }

        return false;
    }

    private bool Fold(PanelAction action)
    {
        bool open = unfolded.Contains(modId!);
        bool wanted = action switch
        {
            PanelAction.Right => true,
            PanelAction.Left => false,
            _ => !open,
        };
        if (wanted == open)
        {
            return false;
        }

        if (wanted)
        {
            unfolded.Add(modId!);
        }
        else
        {
            unfolded.Remove(modId!);
        }

        BuildRows();
        return true;
    }

    private void SelectRow(int index)
    {
        RowIndex = index;
        selectedRows[modId!] = IdOf(Rows[index]);
    }

    private void BuildRows()
    {
        IReadOnlyList<Setting> settings = Mods[ModIndex].Settings;
        var rows = new List<Row>();
        AddSettings(rows, settings.Where(setting => !setting.Advanced), settings);
        List<Setting> advanced = [.. settings.Where(setting => setting.Advanced)];
        if (advanced.Count > 0)
        {
            bool open = unfolded.Contains(modId!);
            rows.Add(new Row(RowKind.AdvancedFold, (open ? "- " : "+ ") + texts.Advanced + $" ({advanced.Count})"));
            if (open)
            {
                rows.AddRange(advanced.Select(setting => new Row(RowKind.Setting, setting.Name, setting)));
            }
        }

        Rows = rows;
        string? last = selectedRows.GetValueOrDefault(modId!);
        int selected = rows.FindIndex(row => row.Selectable && IdOf(row) == last);
        RowIndex = selected >= 0 ? selected : rows.FindIndex(row => row.Selectable);
    }

    // The sections get their titles when the mod has more than one, in the order the mod declared them.
    private void AddSettings(List<Row> rows, IEnumerable<Setting> shown, IReadOnlyList<Setting> all)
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

    private static string IdOf(Row row) => row.Setting?.Id ?? row.Kind.ToString();
}
