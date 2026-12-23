using OTH.ModSettings.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OTH.ModSettings.Game;

/// <summary>One line of the settings list on screen, reused for whichever setting it shows.</summary>
internal sealed class RowView
{
    private const float LabelX = 28;
    private const float Height = PanelGeometry.RowHeight;
    private const float ValueWidth = PanelGeometry.ValueWidth;
    private const float ArrowSize = PanelGeometry.ArrowSize;
    private const float BarInset = PanelGeometry.BarInset;
    // Left of the name, side by side: the change since the panel opened, then the favorite.
    private const float MarkX = 3;
    private const float MarkSize = 8;
    private const float StarX = 12;
    private const float StarSize = 14;

    private readonly GameObject root;
    private readonly Image background;
    private readonly TextMeshProUGUI label;
    private readonly TextMeshProUGUI value;
    private readonly Image left;
    private readonly Image right;
    private readonly Image bar;
    private readonly Image fill;
    private readonly Image mark;
    private readonly Image star;

    public RowView(string name, Transform parent, float y, float width, PanelStyle style)
    {
        background = Widgets.Box(name, parent, 0, y, width, Height, style.Rounded, PanelStyle.Row);
        root = background.gameObject;
        Transform row = root.transform;
        const float valueX = PanelGeometry.ValueX;
        label = Widgets.Label("Label", row, LabelX, 0, valueX - LabelX - 8, Height, style.Text, 24, TextAlignmentOptions.Left);
        value = Widgets.Label("Value", row, valueX + ArrowSize + 4, 0, ValueWidth - (2 * ArrowSize) - 8, Height, style.Text, 24, TextAlignmentOptions.Center);
        left = Widgets.Box("Left", row, valueX + ArrowSize, (Height - ArrowSize) / 2, ArrowSize, ArrowSize, style.Arrow, PanelStyle.Light);
        // The arrow points right: turned over around its left edge, it points left in the place before that edge.
        left.rectTransform.localScale = new Vector3(-1, 1, 1);
        right = Widgets.Box("Right", row, valueX + ValueWidth - ArrowSize, (Height - ArrowSize) / 2, ArrowSize, ArrowSize, style.Arrow, PanelStyle.Light);
        bar = Widgets.Box("Bar", row, valueX + BarInset, Height - 7, ValueWidth - (2 * BarInset), 3, null, PanelStyle.Light);
        mark = Widgets.Box("Mark", row, MarkX, (Height - MarkSize) / 2, MarkSize, MarkSize, style.Rounded, PanelStyle.Selected);
        star = Widgets.Box("Star", row, StarX, (Height - StarSize) / 2, StarSize, StarSize, style.Star, PanelStyle.Selected);
        fill = Widgets.Box("Fill", bar.transform, 0, 0, 0, 3, null, PanelStyle.Light);
    }

    public void Hide() => root.SetActive(false);

    /// <summary>
    /// Shows a line; <paramref name="selected"/> when it is the line the player is on, <paramref name="edited"/> what
    /// shows in place of the value while it is typed or a key waited for, <paramref name="clashes"/> when its key has another use on the same screen. A mark before the name says the value changed since the panel opened, a star that it is a <paramref name="favorite"/>.
    /// </summary>
    public void Show(Row row, bool selected, string? edited, bool clashes, bool favorite, Texts texts)
    {
        root.SetActive(true);
        bool heading = row.Kind == RowKind.Heading;
        Color ink = selected ? PanelStyle.Dark : heading ? PanelStyle.Selected : PanelStyle.Light;
        background.color = selected ? PanelStyle.Selected : heading ? Color.clear : PanelStyle.Row;
        label.text = row.Text;
        label.color = ink;
        label.fontStyle = heading ? FontStyles.UpperCase : FontStyles.Normal;

        Setting? setting = row.Setting;
        bool? on = row.Kind == RowKind.Switch ? row.Owner!.StartsNext : null;
        value.gameObject.SetActive(setting is not null || on is not null);
        mark.gameObject.SetActive(setting?.IsChanged == true || (on is not null && on == row.Owner!.Disabled));
        mark.color = selected ? PanelStyle.Dark : PanelStyle.Selected;
        star.gameObject.SetActive(favorite);
        star.color = mark.color;
        bool moves = row.Moves && edited is null;
        left.gameObject.SetActive(moves);
        right.gameObject.SetActive(moves);
        double? fraction = setting?.Kind == SettingKind.Number && edited is null ? setting.Fraction : null;
        bar.gameObject.SetActive(fraction is not null);
        if (on is { } enabled)
        {
            value.text = enabled ? texts.On : texts.Off;
            value.fontStyle = FontStyles.UpperCase;
            value.color = ink;
            left.color = Faded(ink, enabled ? 1 : PanelStyle.Dimmed);
            right.color = Faded(ink, enabled ? PanelStyle.Dimmed : 1);
            return;
        }

        if (setting is null)
        {
            return;
        }

        value.text = edited ?? (clashes ? setting.ValueText + "  (!)" : setting.ValueText);
        // The mods' free texts and keys keep their case: it is what the mod reads.
        value.fontStyle = setting.Kind is SettingKind.Toggle or SettingKind.Choice ? FontStyles.UpperCase : FontStyles.Normal;
        value.color = clashes && !selected ? PanelStyle.Clash : Faded(ink, setting.Kind == SettingKind.ReadOnly ? PanelStyle.Dimmed : 1);
        left.color = Faded(ink, setting.CanMove(-1) ? 1 : PanelStyle.Dimmed);
        right.color = Faded(ink, setting.CanMove(1) ? 1 : PanelStyle.Dimmed);
        if (fraction is { } share)
        {
            bar.color = Faded(ink, 0.25f);
            fill.color = selected ? PanelStyle.Dark : PanelStyle.Selected;
            fill.rectTransform.sizeDelta = new Vector2((float)share * bar.rectTransform.sizeDelta.x, 3);
        }
    }

    private static Color Faded(Color color, float opacity) => new(color.r, color.g, color.b, color.a * opacity);
}
