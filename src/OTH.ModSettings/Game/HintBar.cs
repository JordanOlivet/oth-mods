using System;
using System.Collections.Generic;
using OTH.ModSettings.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OTH.ModSettings.Game;

/// <summary>
/// The panel's footer, as the game's own: a cap per key, or the game's icon of the pad's button, then what it does. It is
/// laid out from its right edge.
/// </summary>
internal sealed class HintBar(Transform parent, float right, float y, PanelStyle style, WarnOnce warnings)
{
    private const float Height = 28;
    private const float CapPadding = 9;
    private const float CapGap = 4;
    private const float LabelGap = 7;
    private const float HintGap = 22;

    private readonly RectTransform root = Widgets.Area("Hints", parent, 0, y, right, Height);
    private InputIcons? icons;
    private readonly List<(float Left, float Right, PanelAction Action)> places = [];
    private string? shown;

    /// <summary>Draws the hints when they differ from those on screen.</summary>
    public void Show(IReadOnlyList<Hint> hints)
    {
        bool playStation = IsPlayStation(Gamepad.current);
        string signature = playStation + string.Join('|', FlatTexts(hints));
        if (signature == shown)
        {
            return;
        }

        shown = signature;
        places.Clear();
        for (int index = root.childCount - 1; index >= 0; index--)
        {
            UnityEngine.Object.Destroy(root.GetChild(index).gameObject);
        }

        float x = right;
        for (int index = hints.Count - 1; index >= 0; index--)
        {
            Hint hint = hints[index];
            float hintRight = x;
            TextMeshProUGUI label = Widgets.Label($"Hint{index}", root, 0, 0, right, Height, style.Hint, 18, TextAlignmentOptions.Left);
            label.fontStyle = FontStyles.UpperCase;
            label.text = hint.Label;
            x = Place(label.rectTransform, x, label.GetPreferredValues(hint.Label.ToUpperInvariant()).x + 2) - LabelGap;
            for (int cap = hint.Caps.Count - 1; cap >= 0; cap--)
            {
                x = Cap(hint.Caps[cap], x, playStation) - CapGap;
            }

            if (hint.Action is { } action)
            {
                places.Add((x + CapGap, hintRight, action));
            }

            x -= HintGap - CapGap;
        }
    }

    /// <summary>The action of the hint at that point of the screen, in the panel's units.</summary>
    public PanelAction? ActionAt(float x, float pointY)
    {
        if (pointY < y || pointY > y + Height)
        {
            return null;
        }

        foreach ((float left, float rightEdge, PanelAction action) in places)
        {
            if (x >= left && x <= rightEdge)
            {
                return action;
            }
        }

        return null;
    }

    private static IEnumerable<string> FlatTexts(IReadOnlyList<Hint> hints)
    {
        foreach (Hint hint in hints)
        {
            yield return hint.Label;
            foreach (HintCap cap in hint.Caps)
            {
                yield return cap.Text;
            }
        }
    }

    // Puts the object with its right edge there, and gives its left edge.
    private static float Place(RectTransform rect, float rightEdge, float width)
    {
        rect.sizeDelta = new Vector2(width, rect.sizeDelta.y);
        rect.anchoredPosition = new Vector2(rightEdge - width, rect.anchoredPosition.y);
        return rightEdge - width;
    }

    private float Cap(HintCap cap, float rightEdge, bool playStation)
    {
        Sprite? sprite = cap.PadIcon is null ? null : Icon(cap.PadIcon, playStation);
        if (sprite is not null)
        {
            Image icon = Widgets.Box("Icon." + cap.PadIcon, root, 0, 0, Height, Height, sprite, Color.white);
            icon.preserveAspect = true;
            return Place(icon.rectTransform, rightEdge, Height * sprite.rect.width / sprite.rect.height);
        }

        Image box = Widgets.Box("Cap." + cap.Text, root, 0, 1, Height, Height - 2, style.Rounded, PanelStyle.Light);
        TextMeshProUGUI text = Widgets.Label("Label", box.transform, 0, 0, Height, Height - 2, style.Cap, 15, TextAlignmentOptions.Center);
        text.color = Color.black;
        text.overflowMode = TextOverflowModes.Overflow;
        text.text = cap.Text;
        float width = Mathf.Max(Height - 2, text.GetPreferredValues(cap.Text).x + (2 * CapPadding));
        text.rectTransform.sizeDelta = new Vector2(width, Height - 2);
        return Place(box.rectTransform, rightEdge, width);
    }

    private Sprite? Icon(string name, bool playStation)
    {
        if (icons == null)
        {
            var loaded = Resources.FindObjectsOfTypeAll<InputIcons>();
            if (loaded.Length == 0)
            {
                warnings.Warn("The game's button icons are not loaded; the panel's hints show the buttons as text");
                return null;
            }

            icons = loaded[0];
        }

        InputIcons.GamepadIcons set = playStation ? icons.PS : icons.XBOX;
        Sprite? sprite = name switch
        {
            "ButtonSouth" => set.ButtonSouth,
            "ButtonEast" => set.ButtonEast,
            "ButtonWest" => set.ButtonWest,
            "ButtonNorth" => set.ButtonNorth,
            "LeftShoulder" => set.LeftShoulder,
            "RightShoulder" => set.RightShoulder,
            "LeftStickPress" => set.LeftStickPress,
            "DpadLR" => set.DpadLR,
            _ => throw new ArgumentException($"no pad icon named {name}", nameof(name)),
        };
        return sprite == null ? null : sprite;
    }

    public static bool IsPlayStation(Gamepad? pad)
    {
        string type = pad?.GetIl2CppType().Name ?? "";
        return type.Contains("DualShock", StringComparison.Ordinal) || type.Contains("DualSense", StringComparison.Ordinal);
    }
}
