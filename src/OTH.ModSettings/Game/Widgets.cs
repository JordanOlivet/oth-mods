using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OTH.ModSettings.Game;

/// <summary>Makes the panel's objects. Places are from the parent's top left corner, down, in the canvas's units.</summary>
internal static class Widgets
{
    public static RectTransform Area(string name, Transform parent, float x, float y, float width, float height)
    {
        RectTransform rect = new GameObject(name).AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    public static Image Box(string name, Transform parent, float x, float y, float width, float height, Sprite? sprite, Color color)
    {
        Image image = Area(name, parent, x, y, width, height).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.type = sprite != null && sprite.border != Vector4.zero ? Image.Type.Sliced : Image.Type.Simple;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI Label(
        string name, Transform parent, float x, float y, float width, float height, TMP_FontAsset font, float size, TextAlignmentOptions alignment)
    {
        TextMeshProUGUI label = Area(name, parent, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = font;
        label.fontSize = size;
        label.color = PanelStyle.Light;
        label.alignment = alignment;
        label.raycastTarget = false;
        // A mod's own text may hold "<": it is shown, not read as a tag.
        label.richText = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        return label;
    }
}
