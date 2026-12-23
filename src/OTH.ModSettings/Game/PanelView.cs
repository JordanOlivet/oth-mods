using System.Collections.Generic;
using System.Linq;
using OTH.ModSettings.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OTH.ModSettings.Game;

/// <summary>
/// The panel's Unity objects (ADR-019): a canvas of ours above the game's, made once and kept through scene changes. It
/// draws the state and reads no input. Its objects carry stable names, for the command files of <c>tests/e2e/</c>.
/// </summary>
internal sealed class PanelView
{
    public const string RootName = "OTH.ModSettings";

    private const float DescriptionY = PanelGeometry.Top + (PanelGeometry.SettingSlots * PanelGeometry.RowPitch) + 8;
    private const float DescriptionHeight = ((PanelGeometry.ModSlots - PanelGeometry.SettingSlots) * PanelGeometry.RowPitch) - 10;
    // What of a typed text fits in the value's place.
    private const int TypedCharacters = 18;
    // What of a search fits after its title.
    private const int SearchCharacters = 36;
    private const int UsesNamed = 3;
    // Above the game's own canvases: its settings pages are at 31 and 32.
    private const int SortingOrder = 5000;

    private readonly GameObject root;
    private readonly List<ModLine> modLines = [];
    private readonly List<RowView> rows = [];
    private readonly ListWindow modWindow = new(PanelGeometry.ModSlots);
    private readonly ListWindow rowWindow = new(PanelGeometry.SettingSlots);
    private readonly TextMeshProUGUI title;
    private readonly TextMeshProUGUI modName;
    private readonly TextMeshProUGUI modOrigin;
    private readonly TextMeshProUGUI empty;
    private readonly TextMeshProUGUI descriptionName;
    private readonly TextMeshProUGUI description;
    private readonly TextMeshProUGUI descriptionNote;
    private readonly TextMeshProUGUI conflict;
    private readonly HintBar hints;
    private readonly ScrollMark modScroll;
    private readonly ScrollMark rowScroll;
    private string? shownMod;

    public PanelView(PanelStyle style, WarnOnce warnings)
    {
        root = new GameObject(RootName);
        Object.DontDestroyOnLoad(root);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, PanelGeometry.ScreenHeight);
        scaler.matchWidthOrHeight = 1;
        root.AddComponent<GraphicRaycaster>();

        // It takes the event system's selection while the panel is open, so no button of the game hears the pad, and
        // its transparent image the clicks, so none hears the mouse.
        var sink = new GameObject("Sink");
        RectTransform sinkRect = sink.AddComponent<RectTransform>();
        sinkRect.SetParent(root.transform, false);
        sinkRect.anchorMin = Vector2.zero;
        sinkRect.anchorMax = Vector2.one;
        sinkRect.offsetMin = sinkRect.offsetMax = Vector2.zero;
        sink.AddComponent<Image>().color = Color.clear;
        Selectable selectable = sink.AddComponent<Selectable>();
        selectable.transition = Selectable.Transition.None;
        selectable.navigation = new Navigation { mode = Navigation.Mode.None };
        Sink = sink;

        Widgets.Box(
            "Panel", root.transform, PanelGeometry.ModsX - 28, 36, PanelGeometry.SettingsX + PanelGeometry.SettingsWidth - PanelGeometry.ModsX + 56, PanelGeometry.ScreenHeight - 72, style.Rounded, PanelStyle.Panel);
        Transform area = Widgets.Area("Content", root.transform, 0, 0, 1920, PanelGeometry.ScreenHeight);
        title = Widgets.Label("Title", area, PanelGeometry.ModsX, 62, PanelGeometry.ModsWidth, 70, style.Text, 48, TextAlignmentOptions.Left);
        title.fontStyle = FontStyles.UpperCase;
        modName = Widgets.Label("Mod.Name", area, PanelGeometry.SettingsX, 54, PanelGeometry.SettingsWidth, 48, style.Text, 30, TextAlignmentOptions.Left);
        modOrigin = Widgets.Label("Mod.Origin", area, PanelGeometry.SettingsX, 100, PanelGeometry.SettingsWidth, 28, style.Text, 18, TextAlignmentOptions.Left);
        modOrigin.color = Color.Lerp(Color.clear, PanelStyle.Light, 0.7f);

        Transform mods = Widgets.Area("Mods", area, PanelGeometry.ModsX, PanelGeometry.Top, PanelGeometry.ModsWidth, PanelGeometry.ModSlots * PanelGeometry.RowPitch);
        for (int slot = 0; slot < PanelGeometry.ModSlots; slot++)
        {
            modLines.Add(new ModLine($"Mod{slot}", mods, slot * PanelGeometry.RowPitch, PanelGeometry.ModsWidth, style));
        }

        Transform settings = Widgets.Area("Settings", area, PanelGeometry.SettingsX, PanelGeometry.Top, PanelGeometry.SettingsWidth, PanelGeometry.SettingSlots * PanelGeometry.RowPitch);
        for (int slot = 0; slot < PanelGeometry.SettingSlots; slot++)
        {
            rows.Add(new RowView($"Row{slot}", settings, slot * PanelGeometry.RowPitch, PanelGeometry.SettingsWidth, style));
        }

        empty = Widgets.Label("Empty", settings, 28, 0, PanelGeometry.SettingsWidth - 28, PanelGeometry.RowHeight, style.Text, 24, TextAlignmentOptions.Left);
        empty.color = Color.Lerp(Color.clear, PanelStyle.Light, 0.7f);
        Transform box = Widgets.Box("Description", area, PanelGeometry.SettingsX, DescriptionY, PanelGeometry.SettingsWidth, DescriptionHeight, style.Rounded, PanelStyle.Row).transform;
        descriptionName = Widgets.Label("Name", box, 28, 10, PanelGeometry.SettingsWidth - 56, 34, style.Text, 22, TextAlignmentOptions.Left);
        descriptionName.color = PanelStyle.Selected;
        description = Widgets.Label("Text", box, 28, 46, PanelGeometry.SettingsWidth - 56, DescriptionHeight - 110, style.Text, 19, TextAlignmentOptions.TopLeft);
        description.textWrappingMode = TextWrappingModes.Normal;
        // The longest descriptions of the players' mods take six lines at the full size.
        description.enableAutoSizing = true;
        description.fontSizeMin = 14;
        description.fontSizeMax = 19;
        descriptionNote = Widgets.Label("Note", box, 28, DescriptionHeight - 36, PanelGeometry.SettingsWidth - 56, 28, style.Text, 18, TextAlignmentOptions.Left);
        descriptionNote.color = Color.Lerp(Color.clear, PanelStyle.Light, 0.7f);
        conflict = Widgets.Label("Conflict", box, 28, DescriptionHeight - 62, PanelGeometry.SettingsWidth - 56, 28, style.Text, 18, TextAlignmentOptions.Left);
        hints = new HintBar(area, PanelGeometry.SettingsX + PanelGeometry.SettingsWidth, PanelGeometry.Top + (PanelGeometry.ModSlots * PanelGeometry.RowPitch) + 16, style, warnings);
        modScroll = new ScrollMark(mods, PanelGeometry.ModsWidth + 4, (PanelGeometry.ModSlots * PanelGeometry.RowPitch) - 2);
        rowScroll = new ScrollMark(settings, PanelGeometry.SettingsWidth + 6, (PanelGeometry.SettingSlots * PanelGeometry.RowPitch) - 2);
        root.SetActive(false);
    }

    /// <summary>What the event system has selected while the panel is open.</summary>
    public GameObject Sink { get; }

    public void SetVisible(bool visible) => root.SetActive(visible);

    /// <summary>Whether the event system's selection is the panel's; it is taken back when the game took it.</summary>
    public void HoldSelection()
    {
        EventSystem? events = EventSystem.current;
        if (events != null && events.currentSelectedGameObject != Sink)
        {
            events.SetSelectedGameObject(Sink);
        }
    }

    public void Show(PanelState state, Texts texts, IReadOnlyList<Hint> hintList)
    {
        title.text = texts.Mods;
        hints.Show(hintList);
        modWindow.Follow(state.ModIndex, state.Mods.Count, 0);
        modScroll.Show(modWindow, state.Mods.Count);
        for (int slot = 0; slot < modLines.Count; slot++)
        {
            int index = modWindow.First + slot;
            if (index < state.Mods.Count)
            {
                modLines[slot].Show(state.Mods[index], texts, index == state.ModIndex, state.Column == PanelColumn.Mods, index == state.HoveredMod);
            }
            else
            {
                modLines[slot].Hide();
            }
        }

        ModPage? mod = state.Mod;
        string query = state.Searching?.Text ?? state.Query;
        modName.text = mod?.View?.Kind == ViewKind.Search && (state.Searching?.Shown(SearchCharacters) ?? state.Query) is { Length: > 0 } sought
            ? Labelled(mod.Name, sought, texts)
            : mod?.Name ?? "";
        modOrigin.text = mod is null ? "" : mod.View is { } view ? texts.DetailOf(view.Kind) : Origin(mod, texts);
        empty.gameObject.SetActive(state.Rows.All(row => row.Kind == RowKind.Switch));
        empty.rectTransform.anchoredPosition = new Vector2(empty.rectTransform.anchoredPosition.x, -state.Rows.Count * PanelGeometry.RowPitch);
        empty.text = texts.EmptyOf(mod, query);
        if (shownMod != mod?.Id)
        {
            // Another mod's list starts from its top, then follows its own selection.
            rowWindow.Follow(-1, 0, -1);
            shownMod = mod?.Id;
        }

        rowWindow.Follow(state.RowIndex, state.Rows.Count, state.Rows.ToList().FindIndex(row => row.Selectable));
        rowScroll.Show(rowWindow, state.Rows.Count);
        for (int slot = 0; slot < rows.Count; slot++)
        {
            int index = rowWindow.First + slot;
            if (index < state.Rows.Count)
            {
                bool selected = index == state.RowIndex && state.Column == PanelColumn.Settings;
                bool clashes = state.Rows[index].Setting is { IsKey: true } key && state.OtherUsesOf(key).Clashing.Count > 0;
                rows[slot].Show(state.Rows[index], selected, selected ? Edited(state, texts) : null, clashes, state.IsFavorite(state.Rows[index]), texts);
            }
            else
            {
                rows[slot].Hide();
            }
        }

        if (state.Question is { } question)
        {
            descriptionName.text = question.Title;
            description.text = question.Detail;
            descriptionNote.text = "";
            conflict.text = "";
        }
        else
        {
            Describe(state, texts);
        }
    }

    /// <summary>What a click there does, when it is on one of the footer's hints.</summary>
    public PanelAction? HintAt(float x, float y) => hints.ActionAt(x, y);

    public PanelHit HitAt(float x, float y) => PanelGeometry.At(x, y, modWindow.First, rowWindow.First);

    private static string Origin(ModPage mod, Texts texts)
    {
        string origin = string.Join(' ', new[] { mod.Version, mod.Author is null ? null : $"{texts.By} {mod.Author}" }.Where(part => part is not null));
        return texts.StateOf(mod) is { } changed ? $"{origin} ({changed})" : origin;
    }

    private static string? Edited(PanelState state, Texts texts) =>
        state.Typing?.Shown(TypedCharacters)
        ?? (state.Capturing is not { } waiting ? null : waiting.Kind == SettingKind.PadButton ? texts.PressAButton : texts.PressAKey);

    private void ShowOtherUses(OtherUses uses, Texts texts)
    {
        bool clash = uses.Clashing.Count > 0;
        IReadOnlyList<string> named = clash ? uses.Clashing : uses.Elsewhere;
        conflict.color = clash ? PanelStyle.Clash : Color.Lerp(Color.clear, PanelStyle.Light, 0.7f);
        conflict.text = named.Count == 0
            ? ""
            : $"{Labelled(clash ? texts.ClashesWith : texts.UsedElsewhere, string.Join(", ", named.Take(UsesNamed)), texts)}"
                + (named.Count > UsesNamed ? $" (+{named.Count - UsesNamed})" : "");
    }

    private void Describe(PanelState state, Texts texts)
    {
        Row? row = state.Column == PanelColumn.Settings ? state.SelectedRow : null;
        Setting? setting = row?.Setting;
        descriptionName.text = row?.Text ?? "";
        description.text = row?.Kind == RowKind.Switch ? texts.SwitchDetail : setting?.Description ?? "";
        ShowOtherUses(setting is null ? OtherUses.None : state.OtherUsesOf(setting), texts);
        if (state.Capturing is { } waiting)
        {
            descriptionNote.text = waiting.TakesModifiers ? texts.WithModifiers : "";
            return;
        }

        if (state.Typing is { } typed)
        {
            descriptionNote.text = typed.Refused ? texts.NotANumber : texts.TypeAtKeyboard;
            return;
        }

        if (row?.Kind == RowKind.Switch)
        {
            descriptionNote.text = state.SwitchFailed ? texts.SwitchFailed : texts.StateOf(row.Owner!) ?? "";
            return;
        }

        var notes = new List<string>();
        if (setting is not null && setting.Kind != SettingKind.ReadOnly)
        {
            notes.Add(Labelled(texts.Default, setting.DefaultText, texts));
            if (setting.IsChanged)
            {
                notes.Add(Labelled(texts.Before, setting.BeforeText, texts));
            }

            if (setting.Restart)
            {
                notes.Add(texts.NeedsRestart);
            }
        }

        descriptionNote.text = string.Join("   -   ", notes);
    }

    private static string Labelled(string label, string value, Texts texts) => $"{label}{(texts.French ? " : " : ": ")}{value}";

    /// <summary>One line of the mods list.</summary>
    private sealed class ModLine
    {
        // The name's place above a second line, and that line's. A place lower than its font's line shows nothing.
        private const float NameHeight = 28;
        private const float StateHeight = 20;

        private readonly Image background;
        private readonly TextMeshProUGUI label;
        private readonly TextMeshProUGUI state;

        public ModLine(string name, Transform parent, float y, float width, PanelStyle style)
        {
            background = Widgets.Box(name, parent, 0, y, width, PanelGeometry.RowHeight, style.Rounded, PanelStyle.Row);
            label = Widgets.Label("Label", background.transform, 28, 0, width - 40, PanelGeometry.RowHeight, style.Text, 24, TextAlignmentOptions.Left);
            state = Widgets.Label("State", background.transform, 28, PanelGeometry.RowHeight - StateHeight, width - 40, StateHeight, style.Text, 13, TextAlignmentOptions.Left);
        }

        public void Hide() => background.gameObject.SetActive(false);

        public void Show(ModPage mod, Texts texts, bool selected, bool active, bool hovered)
        {
            background.gameObject.SetActive(true);
            background.color = !selected ? (hovered ? PanelStyle.Hovered : PanelStyle.Row) : active ? PanelStyle.Selected : PanelStyle.SelectedElsewhere;
            Color ink = selected && active ? PanelStyle.Dark : PanelStyle.Light;
            label.color = mod.Disabled ? new Color(ink.r, ink.g, ink.b, PanelStyle.Dimmed) : ink;
            label.text = mod.Name;
            // A change that waits is written under the name; a mod that is off is dimmed already.
            bool waits = mod.StartsNext == mod.Disabled;
            label.fontSize = waits ? 19 : 24;
            label.rectTransform.sizeDelta = new Vector2(label.rectTransform.sizeDelta.x, waits ? NameHeight : PanelGeometry.RowHeight);
            state.gameObject.SetActive(waits);
            state.color = ink;
            state.text = texts.StateOf(mod) ?? "";
        }
    }
}
