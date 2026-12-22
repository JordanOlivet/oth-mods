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

    // The game's settings pages: 1080 units high whatever the screen, the rows 42 apart from 141 down.
    private const float ScreenHeight = 1080;
    private const float Top = 141;
    private const float RowPitch = RowView.Height + 2;
    private const float ModsX = 78;
    private const float ModsWidth = 352;
    private const float SettingsX = 446;
    private const float SettingsWidth = 820;
    private const int ModSlots = 19;
    private const int SettingSlots = 14;
    private const float DescriptionY = Top + (SettingSlots * RowPitch) + 8;
    private const float DescriptionHeight = ((ModSlots - SettingSlots) * RowPitch) - 10;
    // Above the game's own canvases: its settings pages are at 31 and 32.
    private const int SortingOrder = 5000;

    private readonly GameObject root;
    private readonly List<ModLine> modLines = [];
    private readonly List<RowView> rows = [];
    private readonly ListWindow modWindow = new(ModSlots);
    private readonly ListWindow rowWindow = new(SettingSlots);
    private readonly TextMeshProUGUI title;
    private readonly TextMeshProUGUI modName;
    private readonly TextMeshProUGUI modOrigin;
    private readonly TextMeshProUGUI empty;
    private readonly TextMeshProUGUI descriptionName;
    private readonly TextMeshProUGUI description;
    private readonly TextMeshProUGUI descriptionNote;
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
        scaler.referenceResolution = new Vector2(1920, ScreenHeight);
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
            "Panel", root.transform, ModsX - 28, 36, SettingsX + SettingsWidth - ModsX + 56, ScreenHeight - 72, style.Rounded, PanelStyle.Panel);
        Transform area = Widgets.Area("Content", root.transform, 0, 0, 1920, ScreenHeight);
        title = Widgets.Label("Title", area, ModsX, 62, ModsWidth, 70, style.Text, 48, TextAlignmentOptions.Left);
        title.fontStyle = FontStyles.UpperCase;
        modName = Widgets.Label("Mod.Name", area, SettingsX, 54, SettingsWidth, 48, style.Text, 30, TextAlignmentOptions.Left);
        modOrigin = Widgets.Label("Mod.Origin", area, SettingsX, 100, SettingsWidth, 28, style.Text, 18, TextAlignmentOptions.Left);
        modOrigin.color = Color.Lerp(Color.clear, PanelStyle.Light, 0.7f);

        Transform mods = Widgets.Area("Mods", area, ModsX, Top, ModsWidth, ModSlots * RowPitch);
        for (int slot = 0; slot < ModSlots; slot++)
        {
            modLines.Add(new ModLine($"Mod{slot}", mods, slot * RowPitch, ModsWidth, style));
        }

        Transform settings = Widgets.Area("Settings", area, SettingsX, Top, SettingsWidth, SettingSlots * RowPitch);
        for (int slot = 0; slot < SettingSlots; slot++)
        {
            rows.Add(new RowView($"Row{slot}", settings, slot * RowPitch, SettingsWidth, style));
        }

        empty = Widgets.Label("Empty", settings, 28, 0, SettingsWidth - 28, RowView.Height, style.Text, 24, TextAlignmentOptions.Left);
        empty.color = Color.Lerp(Color.clear, PanelStyle.Light, 0.7f);
        Transform box = Widgets.Box("Description", area, SettingsX, DescriptionY, SettingsWidth, DescriptionHeight, style.Rounded, PanelStyle.Row).transform;
        descriptionName = Widgets.Label("Name", box, 28, 10, SettingsWidth - 56, 34, style.Text, 22, TextAlignmentOptions.Left);
        descriptionName.color = PanelStyle.Selected;
        description = Widgets.Label("Text", box, 28, 46, SettingsWidth - 56, DescriptionHeight - 84, style.Text, 19, TextAlignmentOptions.TopLeft);
        description.textWrappingMode = TextWrappingModes.Normal;
        // The longest descriptions of the players' mods take six lines at the full size.
        description.enableAutoSizing = true;
        description.fontSizeMin = 14;
        description.fontSizeMax = 19;
        descriptionNote = Widgets.Label("Note", box, 28, DescriptionHeight - 36, SettingsWidth - 56, 28, style.Text, 18, TextAlignmentOptions.Left);
        descriptionNote.color = Color.Lerp(Color.clear, PanelStyle.Light, 0.7f);
        hints = new HintBar(area, SettingsX + SettingsWidth, Top + (ModSlots * RowPitch) + 16, style, warnings);
        modScroll = new ScrollMark(mods, ModsWidth + 4, (ModSlots * RowPitch) - 2);
        rowScroll = new ScrollMark(settings, SettingsWidth + 6, (SettingSlots * RowPitch) - 2);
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
                modLines[slot].Show(state.Mods[index], index == state.ModIndex, state.Column == PanelColumn.Mods);
            }
            else
            {
                modLines[slot].Hide();
            }
        }

        ModPage? mod = state.Mod;
        modName.text = mod?.Name ?? "";
        modOrigin.text = mod is null ? "" : Origin(mod, texts);
        empty.gameObject.SetActive(state.Rows.Count == 0);
        empty.text = texts.NoSettings;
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
                rows[slot].Show(state.Rows[index], index == state.RowIndex && state.Column == PanelColumn.Settings);
            }
            else
            {
                rows[slot].Hide();
            }
        }

        Describe(state.Column == PanelColumn.Settings ? state.SelectedRow : null, texts);
    }

    private static string Origin(ModPage mod, Texts texts)
    {
        string origin = string.Join(' ', new[] { mod.Version, mod.Author is null ? null : $"{texts.By} {mod.Author}" }.Where(part => part is not null));
        return mod.Disabled ? $"{origin} ({texts.Disabled})" : origin;
    }

    private void Describe(Row? row, Texts texts)
    {
        Setting? setting = row?.Setting;
        descriptionName.text = row?.Text ?? "";
        description.text = setting?.Description ?? "";
        string note = setting is null || setting.Kind == SettingKind.ReadOnly ? "" : $"{texts.Default}{(texts.French ? " : " : ": ")}{setting.DefaultText}";
        descriptionNote.text = setting?.Restart == true ? $"{note}   -   {texts.NeedsRestart}" : note;
    }

    /// <summary>One line of the mods list.</summary>
    private sealed class ModLine
    {
        private readonly Image background;
        private readonly TextMeshProUGUI label;

        public ModLine(string name, Transform parent, float y, float width, PanelStyle style)
        {
            background = Widgets.Box(name, parent, 0, y, width, RowView.Height, style.Rounded, PanelStyle.Row);
            label = Widgets.Label("Label", background.transform, 28, 0, width - 40, RowView.Height, style.Text, 24, TextAlignmentOptions.Left);
        }

        public void Hide() => background.gameObject.SetActive(false);

        public void Show(ModPage mod, bool selected, bool active)
        {
            background.gameObject.SetActive(true);
            background.color = !selected ? PanelStyle.Row : active ? PanelStyle.Selected : PanelStyle.SelectedElsewhere;
            Color ink = selected && active ? PanelStyle.Dark : PanelStyle.Light;
            label.color = mod.Disabled ? new Color(ink.r, ink.g, ink.b, PanelStyle.Dimmed) : ink;
            label.text = mod.Name;
        }
    }
}
