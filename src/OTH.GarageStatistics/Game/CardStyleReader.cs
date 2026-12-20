using System;
using System.Collections.Generic;
using System.Linq;
using OTH.GarageStatistics.Core;
using TMPro;
using UnityEngine;

namespace OTH.GarageStatistics.Game;

/// <summary>One of the game's text styles, copied from a text of its description panel.</summary>
internal sealed record GameTextStyle(TMP_FontAsset Font, Material Material, FontStyles FontStyle, double Size, Rgba Color, string Source);

/// <summary>The card's look, taken from the mechanic menu's description panel (spec 4.4).</summary>
internal sealed record CardLook(GameTextStyle Title, GameTextStyle Body);

internal static class CardStyleReader
{
    /// <summary>The title and body styles of the panel; throws when the panel has no text at all.</summary>
    public static CardLook Read(RectTransform panel)
    {
        TMP_Text[] texts = panel.GetComponentsInChildren<TMP_Text>(true).Where(text => text.font != null).ToArray();
        if (texts.Length == 0)
        {
            throw new InvalidOperationException($"the description panel '{panel.name}' has no text to take a style from");
        }

        TMP_Text body = Named(texts, "Description") ?? texts[0];
        TMP_Text title = Named(texts, "Title") ?? body;
        return new CardLook(Style(title), Style(body));
    }

    /// <summary>The panel's direct children that draw its background: named with "Back", "Blur" or "Opacity".</summary>
    public static IEnumerable<Transform> Backgrounds(RectTransform panel)
    {
        for (int index = 0; index < panel.childCount; index++)
        {
            Transform child = panel.GetChild(index);
            string name = child.name;
            if (Contains(name, "Back") || Contains(name, "Blur") || Contains(name, "Opacity"))
            {
                yield return child;
            }
        }
    }

    private static TMP_Text? Named(IEnumerable<TMP_Text> texts, string part) =>
        texts.FirstOrDefault(text => Contains(text.gameObject.name, part));

    private static GameTextStyle Style(TMP_Text text)
    {
        Color color = text.color;
        return new GameTextStyle(
            text.font, text.fontSharedMaterial, text.fontStyle, text.fontSize,
            CardColors.TextFrom(new Rgba(color.r, color.g, color.b, color.a)), text.gameObject.name);
    }

    private static bool Contains(string text, string part) => text.Contains(part, StringComparison.OrdinalIgnoreCase);
}
