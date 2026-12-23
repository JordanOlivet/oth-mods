using System;
using System.Collections.Generic;
using System.Linq;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace OTH.ModSettings.Game;

/// <summary>
/// The look of the game's settings pages, read in the game on 2026-12-22 (journal 2026-12-22-r6-modconfigurator): its
/// colors, its fonts found by name among the loaded ones, and shapes of ours for its rounded rows and arrows.
/// </summary>
internal sealed class PanelStyle
{
    public static readonly Color Light = new Color32(0xFF, 0xF9, 0xEE, 0xFF);
    public static readonly Color Dark = new Color32(0x30, 0x2E, 0x2E, 0xFF);
    public static readonly Color Selected = new Color32(0xFF, 0xD8, 0x65, 0xFF);
    public static readonly Color SelectedElsewhere = new Color32(0xFF, 0xD8, 0x65, 0x48);
    public static readonly Color Clash = new Color32(0xFF, 0x8A, 0x5C, 0xFF);
    public static readonly Color Hovered = new Color32(0xFF, 0xD8, 0x65, 0x2C);
    public static readonly Color Row = new Color32(0, 0, 0, 0x66);
    public static readonly Color Panel = new Color32(0x2A, 0x24, 0x27, 0xFF);
    public const float Dimmed = 0.38f;

    private const string TextFont = "NunitoSans SDF";
    private const string CapFont = "NunitoSans-Black SDF";
    private const string HintFont = "SofiaSansSemiCondensed-Bold SDF";
    // Twice the canvas's 100 pixels per unit: a corner of 4 units is drawn from 8 pixels, sharp at 4K.
    private const float PixelsPerUnit = 200;
    private const int CornerPixels = 8;

    private PanelStyle(TMP_FontAsset text, TMP_FontAsset hint, TMP_FontAsset cap)
    {
        Text = text;
        Hint = hint;
        Cap = cap;
        Rounded = Draw("Rounded", 4 * CornerPixels, CornerPixels, (x, y, size) => RoundedAlpha(x, y, size, CornerPixels));
        Arrow = Draw("Arrow", 32, 0, ArrowAlpha);
        Star = Draw("Star", 64, 0, StarAlpha);
    }

    public TMP_FontAsset Text { get; }

    public TMP_FontAsset Hint { get; }

    /// <summary>The font of the key caps.</summary>
    public TMP_FontAsset Cap { get; }

    public Sprite Rounded { get; }

    /// <summary>A triangle that points right.</summary>
    public Sprite Arrow { get; }

    /// <summary>A star with five points, for the favorites.</summary>
    public Sprite Star { get; }

    /// <summary>The style, or null while no font is loaded yet.</summary>
    public static PanelStyle? Read(WarnOnce warnings)
    {
        List<TMP_FontAsset> fonts = [.. Resources.FindObjectsOfTypeAll<TMP_FontAsset>()];
        if (fonts.Count == 0)
        {
            return null;
        }

        return new PanelStyle(Named(TextFont), Named(HintFont), Named(CapFont));

        TMP_FontAsset Named(string name)
        {
            TMP_FontAsset? font = fonts.FirstOrDefault(candidate => candidate.name == name);
            if (font == null)
            {
                font = fonts[0];
                warnings.Warn($"The game's font '{name}' is not loaded; the panel uses '{font.name}' in its place");
            }

            return font;
        }
    }

    private static Sprite Draw(string name, int size, float border, Func<float, float, int, float> alpha)
    {
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            name = "OTH.ModSettings." + name,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.HideAndDontSave,
        };
        var pixels = new Il2CppStructArray<Color32>(size * size);
        for (int index = 0; index < pixels.Length; index++)
        {
            float opacity = Mathf.Clamp01(alpha((index % size) + 0.5f, (index / size) + 0.5f, size));
            pixels[index] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * opacity));
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        Sprite sprite = Sprite.Create(
            texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), PixelsPerUnit, 0, SpriteMeshType.FullRect,
            new Vector4(border, border, border, border));
        sprite.name = texture.name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }

    // One inside the shape, zero outside, and the share of the pixel covered along the edge.
    private static float RoundedAlpha(float x, float y, int size, float radius)
    {
        float outsideX = Mathf.Max(radius - x, x - (size - radius), 0);
        float outsideY = Mathf.Max(radius - y, y - (size - radius), 0);
        return radius - Mathf.Sqrt((outsideX * outsideX) + (outsideY * outsideY)) + 0.5f;
    }

    private static float ArrowAlpha(float x, float y, int size)
    {
        float left = size * 0.25f, right = size * 0.75f;
        float halfHeight = (right - x) * 0.9f;
        return Mathf.Min(x - left, halfHeight - Mathf.Abs(y - (size * 0.5f))) + 0.5f;
    }

    // Each point is folded onto half a branch, whose edge runs from the tip to the hollow between two branches.
    private static float StarAlpha(float x, float y, int size)
    {
        const float half = Mathf.PI / 5;
        float outer = (size * 0.5f) - 1, inner = outer * 0.45f;
        float dx = x - (size * 0.5f), dy = y - (size * 0.47f);
        float angle = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(dx, dy) + half, 2 * half) - half);
        float radius = Mathf.Sqrt((dx * dx) + (dy * dy));
        float along = radius * Mathf.Cos(angle), aside = radius * Mathf.Sin(angle);
        float hollowX = inner * Mathf.Cos(half), hollowY = inner * Mathf.Sin(half);
        float edgeX = hollowX - outer, edgeY = hollowY;
        return (((along - outer) * -edgeY) + (aside * edgeX)) / Mathf.Sqrt((edgeX * edgeX) + (edgeY * edgeY)) + 0.5f;
    }
}
