using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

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
    private SettingSearch search = new("");
    // What a search dropped goes back to, lines included: a view made anew could have lost the one the player was on.
    private (int Mod, PanelColumn Column, IReadOnlyList<Row> Rows, int Row) beforeSearch;

    public IReadOnlyList<ModPage> Mods { get; private set; } = [];

    public Favorites Favorites { get; private set; } = Favorites.Parse(null);

    public PanelColumn Column { get; private set; }

    public int ModIndex { get; private set; }

    public IReadOnlyList<Row> Rows { get; private set; } = [];

    /// <summary>The selected row of the settings list, -1 when the mod has none.</summary>
    public int RowIndex { get; private set; } = -1;

    /// <summary>The mod under the mouse, only lit until it is clicked; -1 when there is none.</summary>
    public int HoveredMod { get; private set; } = -1;

    /// <summary>The value being typed: every other action waits until it is kept or dropped.</summary>
    public TypedText? Typing { get; private set; }

    /// <summary>The search being typed: its results follow each character.</summary>
    public TypedLine? Searching { get; private set; }

    /// <summary>The last search kept, which outlives the panel's closing.</summary>
    public string Query { get; private set; } = "";

    /// <summary>The line the keyboard writes to, a value's or the search's.</summary>
    public TypedLine? Line => Typing ?? Searching;

    /// <summary>The key or pad button waited for: the next one pressed becomes its value.</summary>
    public Setting? Capturing { get; private set; }

    /// <summary>What the panel waits an answer to.</summary>
    public PanelQuestion? Question { get; private set; }

    /// <summary>Whether the last action could not rename the mod's DLL.</summary>
    public bool SwitchFailed { get; private set; }

    // The list does not move while the panel waits for one thing.
    private bool Busy => Line is not null || Capturing is not null || Question is not null;

    /// <summary>The settings a reset of the whole mod changes.</summary>
    public IReadOnlyList<Setting> ResetByMod => Mod?.Settings.Where(setting => setting.ResetWithMod).ToList() ?? [];

    public ModPage? Mod => ModIndex < Mods.Count ? Mods[ModIndex] : null;

    public Row? SelectedRow => RowIndex >= 0 ? Rows[RowIndex] : null;

    /// <summary>The panel opens on this list, where the player left it when that mod and setting are still there.</summary>
    public void Open(IReadOnlyList<ModPage> pages, Texts panelTexts, IReadOnlyList<KeyUse>? keysOfTheGame = null, Favorites? favorites = null)
    {
        texts = panelTexts;
        Typing = null;
        Searching = null;
        Find(Query);
        Capturing = null;
        Question = null;
        SwitchFailed = false;
        HoveredMod = -1;
        gameKeys = keysOfTheGame ?? [];
        Favorites = favorites ?? Favorites.Parse(null);
        Mods = [.. GatheredView.Above(pages, Favorites, (mod, setting) => search.Finds(mod, setting), texts), .. pages];
        int known = Mods.ToList().FindIndex(mod => mod.Id == modId);
        // The first time, on the first mod rather than on the views above it.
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
            : Searching is not null ? InSearch(Searching, action)
            : Capturing is not null ? InCapture(Capturing, action)
            : Question is not null ? InQuestion(Question, action)
            : action == PanelAction.Search ? StartSearch()
            : Column == PanelColumn.Mods ? InMods(action)
            : InSettings(action);
    }

    /// <summary>What a press of the keyboard asks: on the search's line, Enter types, which a pad cannot.</summary>
    public PanelAction FromKeyboard(PanelAction action) =>
        action == PanelAction.Accept && !Busy && Column == PanelColumn.Mods && Mod?.View?.Kind == ViewKind.Search ? PanelAction.Search : action;

    /// <summary>The line typed changed: the search shows what it finds now.</summary>
    public void LineChanged()
    {
        if (Searching is { } line)
        {
            Find(line.Text);
            // On the first setting found, not on one an earlier search was on.
            selectedRows.Remove(modId!);
            BuildRows();
        }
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
            return Mod!.View?.Kind == ViewKind.Search ? StartSearch() : new PanelEffect(true);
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
            from other in mod.Settings
            where !ReferenceEquals(other, setting)
            let use = UseOf(other, mod.Name)
            where use is not null
            select use;
        ILookup<bool, string> uses = mods.Concat(gameKeys).Where(own.Meets).ToLookup(own.SharesAPlace, use => $"{use.Owner} ({use.Action})");
        return new OtherUses([.. uses[true].Distinct()], [.. uses[false].Distinct()]);
    }

    /// <summary>Whether the line is of a setting the player marked.</summary>
    public bool IsFavorite(Row row) => row.Setting is { } setting && Favorites.Contains(row.Owner ?? Mod!, setting);

    /// <summary>The mod a setting is of, also when a view shows it.</summary>
    public string OwnerOf(Setting setting) => Mods.First(mod => mod.Settings.Contains(setting)).Name;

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

    private void Find(string text) => search = new SettingSearch(text);

    private PanelEffect StartSearch()
    {
        beforeSearch = (ModIndex, Column, Rows, RowIndex);
        SelectMod(Mods.ToList().FindIndex(mod => mod.View?.Kind == ViewKind.Search));
        Column = PanelColumn.Mods;
        Searching = new TypedLine(Query);
        return new PanelEffect(true);
    }

    private PanelEffect InSearch(TypedLine line, PanelAction action)
    {
        switch (action)
        {
            case PanelAction.Back:
                Searching = null;
                Find(Query);
                SelectMod(beforeSearch.Mod);
                Column = beforeSearch.Column;
                Rows = beforeSearch.Rows;
                RowIndex = beforeSearch.Row;
                if (RowIndex >= 0)
                {
                    SelectRow(RowIndex);
                }

                return new PanelEffect(true);
            case PanelAction.Accept:
                Searching = null;
                Query = line.Text;
                Column = RowIndex >= 0 ? PanelColumn.Settings : PanelColumn.Mods;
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
        if (action == PanelAction.Favorite)
        {
            Favorites.Toggle(row.Owner ?? Mod!, setting);
            return new PanelEffect(true, FavoritesChanged: true);
        }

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
            if (Mods[index].HasSettings)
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
        selectedRows[modId!] = RowBuilder.IdOf(Rows[index]);
    }

    // A view keeps its lines until the player comes back to it: a setting put back to its default, or a mark taken off, can still be undone.
    private void BuildRows()
    {
        List<Row> rows = RowBuilder.Build(Mods[ModIndex], texts, unfolded.Contains(modId!));
        Rows = rows;
        string? last = selectedRows.GetValueOrDefault(modId!);
        int selected = rows.FindIndex(row => row.Selectable && RowBuilder.IdOf(row) == last);
        if (selected < 0)
        {
            // Not on the switch when there is a setting: a press too many would turn the mod off.
            selected = rows.FindIndex(row => row.Selectable && row.Kind != RowKind.Switch);
        }

        RowIndex = selected >= 0 ? selected : rows.FindIndex(row => row.Selectable);
    }
}
