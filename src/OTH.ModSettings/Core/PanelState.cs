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

    /// <summary>The setting back to its default, or the whole mod from the mods list.</summary>
    Reset,

    /// <summary>The setting back to its value from before the panel opened.</summary>
    Restore,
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

    /// <summary>Turns the mod on or off at the next start.</summary>
    Switch,
    Setting,

    /// <summary>Folds or unfolds the advanced settings.</summary>
    AdvancedFold,

    /// <summary>In the Keys view, resets the keys of the mod above.</summary>
    KeysReset,
}

/// <summary>One line of the settings list.</summary>
internal sealed record Row(RowKind Kind, string Text, Setting? Setting = null, ModPage? Owner = null)
{
    public bool Selectable => Kind != RowKind.Heading;

    /// <summary>Whether left and right change it.</summary>
    public bool Moves => Kind == RowKind.Switch || Setting?.Moves == true;
}

/// <summary>What the panel asks before it resets several settings, or turns a mod on or off with an effect on others.</summary>
internal sealed record PanelQuestion(string Title, string Detail, IReadOnlyList<Setting> Settings)
{
    /// <summary>The mods a yes turns on or off, in that order.</summary>
    public IReadOnlyList<ModPage> Turned { get; init; } = [];

    public bool On { get; init; }
}

/// <summary>
/// The other uses of a setting's key, each as "owner (action)": those that fire on a screen where it does too, and those
/// that never meet it.
/// </summary>
internal sealed record OtherUses(IReadOnlyList<string> Clashing, IReadOnlyList<string> Elsewhere)
{
    public static readonly OtherUses None = new([], []);
}

/// <summary>What an action did, for the caller to act on.</summary>
internal readonly record struct PanelEffect(bool Redraw, bool Close = false, IReadOnlyList<Setting>? Changed = null);

/// <summary>
/// Where the player is in the panel and what each action does there (the plan's "Controls"). It outlives the panel's
/// closing: the panel opens again on the last mod and setting.
/// </summary>
internal sealed class PanelState
{
    // The selected row of each mod visited, by the mod's id.
    private readonly Dictionary<string, string> selectedRows = [];
    private readonly HashSet<string> unfolded = [];
    private IReadOnlyList<KeyUse> gameKeys = [];
    private string? modId;
    private Texts texts = new(Language.English);

    public IReadOnlyList<ModPage> Mods { get; private set; } = [];

    public PanelColumn Column { get; private set; }

    public int ModIndex { get; private set; }

    public IReadOnlyList<Row> Rows { get; private set; } = [];

    /// <summary>The selected row of the settings list, -1 when the mod has none.</summary>
    public int RowIndex { get; private set; } = -1;

    /// <summary>The mod under the mouse, only lit until it is clicked; -1 when there is none.</summary>
    public int HoveredMod { get; private set; } = -1;

    /// <summary>The value being typed: every other action waits until it is kept or dropped.</summary>
    public TypedText? Typing { get; private set; }

    /// <summary>The key or pad button waited for: the next one pressed becomes its value.</summary>
    public Setting? Capturing { get; private set; }

    /// <summary>What the panel waits an answer to.</summary>
    public PanelQuestion? Question { get; private set; }

    /// <summary>Whether the last action could not rename the mod's DLL.</summary>
    public bool SwitchFailed { get; private set; }

    // The list does not move while the panel waits for one thing.
    private bool Busy => Typing is not null || Capturing is not null || Question is not null;

    /// <summary>The settings a reset of the whole mod changes.</summary>
    public IReadOnlyList<Setting> ResetByMod => Mod?.Settings.Where(setting => setting.ResetWithMod).ToList() ?? [];

    public ModPage? Mod => ModIndex < Mods.Count ? Mods[ModIndex] : null;

    public Row? SelectedRow => RowIndex >= 0 ? Rows[RowIndex] : null;

    /// <summary>The panel opens on this list, where the player left it when that mod and setting are still there.</summary>
    public void Open(IReadOnlyList<ModPage> pages, Texts panelTexts, IReadOnlyList<KeyUse>? keysOfTheGame = null)
    {
        texts = panelTexts;
        Typing = null;
        Capturing = null;
        Question = null;
        SwitchFailed = false;
        HoveredMod = -1;
        gameKeys = keysOfTheGame ?? [];
        Mods = ModCatalog.KeysView(pages, texts) is { } keys ? [keys, .. pages] : pages;
        int known = Mods.ToList().FindIndex(mod => mod.Id == modId);
        // The first time, on the first mod rather than on the Keys view above it.
        SelectMod(known >= 0 ? known : Mods.Count - pages.Count);
        if (known < 0 || RowIndex < 0)
        {
            Column = PanelColumn.Mods;
        }
    }

    public PanelEffect Apply(PanelAction action)
    {
        SwitchFailed = false;
        return Typing is not null ? InTyping(Typing, action)
            : Capturing is not null ? InCapture(Capturing, action)
            : Question is not null ? InQuestion(Question, action)
            : Column == PanelColumn.Mods ? InMods(action)
            : InSettings(action);
    }

    /// <summary>The mouse moved over a setting: it is selected. A mod is only lit until a click, or crossing the list would change it.</summary>
    public PanelEffect Point(PanelHit hit)
    {
        if (Busy)
        {
            return default;
        }

        int hovered = hit.Zone == HitZone.Mod && hit.Index < Mods.Count ? hit.Index : -1;
        bool lit = hovered != HoveredMod;
        HoveredMod = hovered;
        if (hit.Zone is HitZone.None or HitZone.Mod || !CanSelect(hit.Index) || (Column == PanelColumn.Settings && RowIndex == hit.Index))
        {
            return new PanelEffect(lit);
        }

        Column = PanelColumn.Settings;
        SelectRow(hit.Index);
        return new PanelEffect(true);
    }

    /// <summary>The mouse's left button went down there.</summary>
    public PanelEffect Click(PanelHit hit)
    {
        if (Busy)
        {
            return default;
        }

        if (hit.Zone == HitZone.Mod)
        {
            if (!SelectMod(hit.Index))
            {
                return default;
            }

            Column = PanelColumn.Mods;
            return new PanelEffect(true);
        }

        PanelEffect pointed = Point(hit);
        if (hit.Zone == HitZone.None || !CanSelect(hit.Index))
        {
            return default;
        }

        Row row = SelectedRow!;
        PanelEffect done = hit.Zone switch
        {
            _ when row.Kind is RowKind.AdvancedFold or RowKind.KeysReset => Apply(PanelAction.Accept),
            HitZone.LeftArrow when row.Moves => Apply(PanelAction.Left),
            HitZone.RightArrow when row.Moves => Apply(PanelAction.Right),
            HitZone.Value when row.Setting?.Fraction is not null => Slide(hit.Fraction),
            HitZone.Value => Apply(PanelAction.Accept),
            _ => default,
        };
        return done with { Redraw = done.Redraw || pointed.Redraw };
    }

    /// <summary>Whether the click there took hold of a bar: the selected setting's own, not one selected elsewhere.</summary>
    public bool HoldsBar(PanelHit hit) =>
        !Busy && hit.Zone == HitZone.Value && Column == PanelColumn.Settings && hit.Index == RowIndex && SelectedRow?.Setting?.Fraction is not null;

    /// <summary>The selected number set to that place on its bar, while the mouse holds it.</summary>
    public PanelEffect Slide(double fraction)
    {
        Setting? setting = Column == PanelColumn.Settings ? SelectedRow?.Setting : null;
        return setting is { Range: { } range } && setting.SetNumber(NumberSteps.At(fraction, setting.Step, range)) ? Changed(setting) : default;
    }

    /// <summary>The key pressed, for the setting that waits for it.</summary>
    public PanelEffect Capture(KeyCombination keys) => EndCapture(setting => setting.SetKeys(keys));

    /// <summary>The pad button pressed, by its name in Unity's <c>Gamepad</c>.</summary>
    public PanelEffect CaptureButton(string name) => EndCapture(setting => setting.SetText(name));

    /// <summary>The other uses of a setting's key or button, by the mods and by the game.</summary>
    public OtherUses OtherUsesOf(Setting setting)
    {
        if (UseOf(setting, "") is not { } own)
        {
            return OtherUses.None;
        }

        IEnumerable<KeyUse> mods =
            from mod in Mods
            where mod.KeyOwners is null
            from other in mod.Settings
            where !ReferenceEquals(other, setting)
            let use = UseOf(other, mod.Name)
            where use is not null
            select use;
        ILookup<bool, string> uses = mods.Concat(gameKeys).Where(own.Meets).ToLookup(own.SharesAPlace, use => $"{use.Owner} ({use.Action})");
        return new OtherUses([.. uses[true].Distinct()], [.. uses[false].Distinct()]);
    }

    /// <summary>The mod a setting is of, also when the Keys view shows it.</summary>
    public string OwnerOf(Setting setting) => Mods.First(mod => mod.KeyOwners is null && mod.Settings.Contains(setting)).Name;

    private static KeyUse? UseOf(Setting setting, string owner) =>
        setting.Keys is { } keys ? new KeyUse(owner, setting.Name, keys, !setting.TakesModifiers, setting.Places)
        : setting.Kind == SettingKind.PadButton && ControlLabels.ButtonNamed(setting.Value as string) is { } button
            ? new KeyUse(owner, setting.Name, new KeyCombination(false, false, false, button), true, setting.Places)
        : null;

    private PanelEffect EndCapture(Func<Setting, bool> set)
    {
        Setting? setting = Capturing;
        Capturing = null;
        return setting is null ? default : set(setting) ? Changed(setting) : new PanelEffect(true);
    }

    private PanelEffect InCapture(Setting setting, PanelAction action) => action switch
    {
        PanelAction.Back => EndCapture(_ => false),
        PanelAction.Reset when setting.CanBeEmpty => EndCapture(waiting => waiting.SetKeys(null)),
        _ => default,
    };

    private static PanelEffect Changed(params Setting[] settings) => new(true, Changed: settings);

    private bool CanSelect(int row) => row >= 0 && row < Rows.Count && Rows[row].Selectable;

    private PanelEffect InTyping(TypedText typed, PanelAction action)
    {
        switch (action)
        {
            case PanelAction.Back:
                Typing = null;
                return new PanelEffect(true);
            case PanelAction.Accept when typed.Keep(out bool changed):
                Typing = null;
                return changed ? Changed(typed.Setting) : new PanelEffect(true);
            case PanelAction.Accept:
                return new PanelEffect(true);
            default:
                return default;
        }
    }

    private PanelEffect InQuestion(PanelQuestion question, PanelAction action)
    {
        switch (action)
        {
            case PanelAction.Back:
                Question = null;
                return new PanelEffect(true);
            case PanelAction.Accept when question.Turned.Count > 0:
                Question = null;
                return Turn(question.Turned, question.On);
            case PanelAction.Accept:
                Question = null;
                return Changed([.. question.Settings.Where(setting => setting.ResetToDefault())]);
            default:
                return default;
        }
    }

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
            case PanelAction.Reset when ResetByMod is { Count: > 0 } settings:
                Question = new PanelQuestion(texts.ConfirmReset(Mod!.Name), texts.ResetScope(settings.Count), settings);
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

        if (row.Kind == RowKind.KeysReset)
        {
            return new PanelEffect(action == PanelAction.Accept && AskKeysReset(row.Owner!));
        }

        if (row.Kind == RowKind.Switch)
        {
            return Switch(row.Owner!, action);
        }

        Setting setting = row.Setting!;
        if (action == PanelAction.Accept && setting.IsKey)
        {
            Capturing = setting;
            return new PanelEffect(true);
        }

        if (action == PanelAction.Accept && setting.Kind is (SettingKind.Number or SettingKind.Text))
        {
            Typing = new TypedText(setting);
            return new PanelEffect(true);
        }

        bool changed = action switch
        {
            PanelAction.Left => setting.Move(-1),
            PanelAction.Right => setting.Move(1),
            PanelAction.Accept => setting.Press(),
            PanelAction.Reset => setting.ResetToDefault(),
            PanelAction.Restore => setting.RestoreBefore(),
            _ => false,
        };
        return changed ? Changed(setting) : default;
    }

    private PanelEffect Switch(ModPage mod, PanelAction action)
    {
        bool on = mod.StartsNext;
        bool wanted = action switch
        {
            PanelAction.Left => false,
            PanelAction.Right => true,
            PanelAction.Accept => !on,
            _ => on,
        };
        if (wanted == on)
        {
            return default;
        }

        if (!wanted && mod.DependentsIn(Mods) is { Count: > 0 } dependents)
        {
            Question = new PanelQuestion(texts.ConfirmTurnOff(mod.Name), texts.NeededBy([.. dependents.Select(other => other.Name)]), []) { Turned = [mod] };
            return new PanelEffect(true);
        }

        if (wanted && mod.MissingIn(Mods) is { Count: > 0 } missing)
        {
            Question = new PanelQuestion(texts.ConfirmTurnOn(mod.Name), texts.Needs([.. missing.Select(other => other.Name)]), []) { Turned = [.. missing, mod], On = true };
            return new PanelEffect(true);
        }

        return Turn([mod], wanted);
    }

    // Stops at the first that fails: a mod is not turned on without what it needs.
    private PanelEffect Turn(IReadOnlyList<ModPage> mods, bool on)
    {
        // Two mods of one DLL share its file: the second finds it renamed.
        SwitchFailed = !mods.All(mod => mod.File!.Enabled == on || mod.File.TrySetEnabled(on));
        return new PanelEffect(true);
    }

    private bool AskKeysReset(ModPage owner)
    {
        List<Setting> keys = [.. owner.Settings.Where(setting => setting.IsKey && !setting.IsDefault)];
        if (keys.Count == 0)
        {
            return false;
        }

        Question = new PanelQuestion(texts.ConfirmKeysReset(owner.Name), texts.KeysResetScope(keys.Count), keys);
        return true;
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
        if (Mods[ModIndex].KeyOwners is { } owners)
        {
            AddKeys(rows, owners);
            Show(rows);
            return;
        }

        if (Mods[ModIndex].File is not null)
        {
            rows.Add(new Row(RowKind.Switch, texts.ModEnabled, null, Mods[ModIndex]));
        }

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

        Show(rows);
    }

    private void Show(List<Row> rows)
    {
        Rows = rows;
        string? last = selectedRows.GetValueOrDefault(modId!);
        int selected = rows.FindIndex(row => row.Selectable && IdOf(row) == last);
        if (selected < 0)
        {
            // Not on the switch when there is a setting: a press too many would turn the mod off.
            selected = rows.FindIndex(row => row.Selectable && row.Kind != RowKind.Switch);
        }

        RowIndex = selected >= 0 ? selected : rows.FindIndex(row => row.Selectable);
    }

    // The advanced keys too: a key is looked for here because it does something unexpected.
    private void AddKeys(List<Row> rows, IReadOnlyList<ModPage> owners)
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

    private static string IdOf(Row row) => row.Owner?.Id + "/" + (row.Setting?.Id ?? row.Kind.ToString());
}
