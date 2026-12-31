using System;
using System.Collections.Generic;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// One key or pad button of a hint: its name in a box, or the game's sprite <paramref name="Icon"/> when found, drawn
/// <paramref name="IconAspect"/> times as wide as high.
/// </summary>
internal sealed record KeyCap(string Text, string? Icon = null, double IconAspect = 1);

/// <summary>
/// One control hint of the footer (spec 4.10): its key caps, then its label; a held one starts with the word "hold".
/// <paramref name="Key"/> names its objects ("Footer.Compare.Label").
/// </summary>
internal sealed record FooterHint(string Key, IReadOnlyList<KeyCap> Caps, string Label, bool Held = false);

/// <summary>
/// Places the footer's hints on one row under a divider (spec 4.10). The row is built left to right, then scaled down
/// as a whole when it is wider than the card's inner width.
/// </summary>
internal sealed class CardFooter
{
    public const string Separator = "·";
    public const string CapSeparator = "/";

    private const double MinIconAspect = 0.8;
    private const double MaxIconAspect = 2.4;

    private readonly string hold;
    private readonly double fs;
    private readonly double rowHeight;
    private readonly Rgba primary;
    private readonly Rgba dim;
    private readonly Func<string, TextStyle, double> measure;
    private readonly List<CardElement> items = [];
    private double x;

    private CardFooter(string hold, CardMetrics metrics, Rgba primary, Func<string, TextStyle, double> measure)
    {
        this.hold = hold;
        fs = metrics.Fs;
        rowHeight = metrics.Units(1.25);
        this.primary = primary;
        dim = CardColors.Dim(primary);
        this.measure = measure;
    }

    /// <summary>The height the footer takes under the content: half a gap, the divider, half a gap and the row.</summary>
    public static double Room(CardMetrics metrics) => metrics.Gap + CardMetrics.DividerHeight + metrics.Units(1.25);

    /// <summary>Adds the footer's elements from <paramref name="top"/>, and gives its bottom; <paramref name="hold"/> starts a held hint.</summary>
    public static double Place(
        IReadOnlyList<FooterHint> hints, string hold, double top, CardMetrics metrics, Rgba primary, Func<string, TextStyle, double> measure,
        List<CardElement> elements)
    {
        double y = top + 0.5 * metrics.Gap;
        elements.Add(new CardBox("Footer.Divider", new CardRect(CardMetrics.Padding, y, CardMetrics.InnerWidth, CardMetrics.DividerHeight), CardColors.Divider));
        y += CardMetrics.DividerHeight + 0.5 * metrics.Gap;
        var footer = new CardFooter(hold, metrics, primary, measure);
        footer.Row(hints);
        footer.Emit(y, elements);
        return y + footer.rowHeight;
    }

    private TextStyle Style => new(CardFont.Body, 0.8 * fs);

    private void Row(IReadOnlyList<FooterHint> hints)
    {
        for (int index = 0; index < hints.Count; index++)
        {
            if (index > 0)
            {
                x += 0.3 * fs;
                Text($"Footer.Separator{index}", Separator, dim);
                x += 0.3 * fs;
            }

            Hint(hints[index]);
        }
    }

    private void Hint(FooterHint hint)
    {
        string name = "Footer." + hint.Key;
        if (hint.Held)
        {
            Text(name + ".Hold", hold, dim);
            x += 0.3 * fs;
        }

        for (int index = 0; index < hint.Caps.Count; index++)
        {
            if (index > 0)
            {
                x += 0.15 * fs;
                Text($"{name}.Slash{index}", CapSeparator, dim);
                x += 0.15 * fs;
            }

            Cap($"{name}.Cap{index}", hint.Caps[index]);
        }

        x += 0.3 * fs;
        Text(name + ".Label", hint.Label, primary);
    }

    private void Cap(string name, KeyCap cap)
    {
        if (cap.Icon is { } icon)
        {
            double width = rowHeight * Math.Clamp(cap.IconAspect, MinIconAspect, MaxIconAspect);
            items.Add(new CardIcon(name, new CardRect(x, 0, width, rowHeight), icon));
            x += width;
            return;
        }

        double boxWidth = Math.Max(rowHeight, measure(cap.Text, Style) + 0.7 * fs);
        var rect = new CardRect(x, 0, boxWidth, rowHeight);
        items.Add(new CardBox(name, rect, CardColors.KeyCap));
        items.Add(new CardText(name + ".Label", rect, cap.Text, Style, primary, TextAlign.Center));
        x += boxWidth;
    }

    private void Text(string name, string text, Rgba color)
    {
        double width = measure(text, Style);
        items.Add(new CardText(name, new CardRect(x, 0, width, rowHeight), text, Style, color, TextAlign.Left));
        x += width;
    }

    // Every element at its place on the row at y; a row wider than the inner width shrinks about its middle line.
    private void Emit(double y, List<CardElement> elements)
    {
        double scale = x > CardMetrics.InnerWidth ? CardMetrics.InnerWidth / x : 1;
        foreach (CardElement element in items)
        {
            CardRect rect = element.Rect;
            double height = rect.Height * scale;
            var placed = new CardRect(CardMetrics.Padding + rect.X * scale, y + (rowHeight - height) / 2, rect.Width * scale, height);
            elements.Add(element switch
            {
                CardText text => text with { Rect = placed, Style = text.Style with { Size = text.Style.Size * scale } },
                _ => element with { Rect = placed },
            });
        }
    }
}
