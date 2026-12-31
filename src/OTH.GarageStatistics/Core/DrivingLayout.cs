using System;
using System.Collections.Generic;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// Places the Driving tab's body under the header and the comparison row (spec 4.8): the "effect unknown" notice, the
/// schematic, the tip-over angles, the gear chips and the driving rows.
/// </summary>
internal sealed class DrivingLayout
{
    private const double Left = CardMetrics.Padding;
    private const double Right = CardMetrics.Padding + CardMetrics.InnerWidth;
    private const double HeadingSpacing = 3;
    private const double NameShare = 0.34;
    private const double CompareNameShare = 0.27;
    private const double CompareValueShare = 0.42;
    private const double DividerSpace = 0.7;
    private const double SchematicSpace = 0.6;

    private readonly CardMetrics metrics;
    private readonly Rgba primary;
    private readonly Rgba dim;
    private readonly List<CardElement> elements;
    private readonly DrivingModel model;
    private readonly CardTexts texts;
    private readonly bool comparing;
    private readonly bool compareRow;
    private readonly bool effectUnknown;
    private readonly bool schematic;
    private readonly List<PlacedChip> chips;

    public DrivingLayout(
        CardModel card, bool schematic, CardMetrics metrics, Rgba primary, Func<string, TextStyle, double> measure, List<CardElement> elements)
    {
        model = card.Driving;
        texts = card.Texts;
        comparing = card.Compare is not null;
        compareRow = CardLayout.HasCompareRow(card);
        effectUnknown = card.EffectUnknown;
        this.schematic = schematic;
        this.metrics = metrics;
        this.primary = primary;
        dim = CardColors.Dim(primary);
        this.elements = elements;
        chips = Wrap(model.Gears, metrics, measure);
    }

    private double Fs => metrics.Fs;

    private double RowHeight => metrics.Units(1.2);

    private double HeadingHeight => metrics.Units(0.95);

    private double ChipHeight => metrics.Units(1.2);

    private int ChipLines => chips.Count == 0 ? 0 : chips[^1].Line + 1;

    /// <summary>The room the schematic takes off the rows', which it does not scale with them.</summary>
    public double SchematicRoom => schematic ? SchematicLayout.Height(metrics) : 0;

    /// <summary>The height the comparison row and the body's rows and gaps take unscaled, the schematic apart.</summary>
    public double Need() =>
        (compareRow ? metrics.SpecRow : 0)
        + (effectUnknown ? metrics.SpecRow : 0)
        + (schematic ? SchematicSpace * metrics.Gap : 0)
        + 2 * HeadingHeight + (model.TipRows.Count + model.Rows.Count) * RowHeight
        + 2 * (2 * DividerSpace * metrics.Gap + CardMetrics.DividerHeight)
        + ChipLines * ChipHeight + Math.Max(0, ChipLines - 1) * 0.3 * Fs;

    /// <summary>Adds the body's elements from <paramref name="top"/>, rows and gaps scaled by <paramref name="scale"/>; gives its bottom.</summary>
    public double Place(double top, double scale)
    {
        double rowHeight = RowHeight * scale;
        double headingHeight = HeadingHeight * scale;
        double gap = metrics.Gap * scale;
        double y = top;
        if (effectUnknown)
        {
            double notice = metrics.SpecRow * scale;
            elements.Add(new CardText(
                "Notice.EffectUnknown", new CardRect(Left, y, CardMetrics.InnerWidth, notice), texts.EffectUnknown,
                new TextStyle(CardFont.Body, 0.9 * Fs), CardColors.Accent, TextAlign.Left));
            y += notice;
        }

        if (schematic)
        {
            double height = SchematicLayout.Height(metrics);
            SchematicLayout.Place(model.Schematic, texts, new CardRect(Left, y, CardMetrics.InnerWidth, height), metrics, primary, elements);
            y += height + SchematicSpace * gap;
        }

        y = Heading("Driving.Heading.Tip", texts.TipHeading, y, headingHeight);
        y = Rows(model.TipRows, y, rowHeight);
        y = Divider("Divider.Driving.Gears", y, gap);
        y = Heading("Driving.Heading.Gears", model.GearHeading, y, headingHeight);
        y = Chips(y, ChipHeight * scale, 0.3 * Fs * scale);
        y = Divider("Divider.Driving.Rows", y, gap);
        return Rows(model.Rows, y, rowHeight);
    }

    private double Heading(string name, string text, double y, double height)
    {
        elements.Add(new CardText(
            name, new CardRect(Left, y, CardMetrics.InnerWidth, height), text, new TextStyle(CardFont.Body, 0.78 * Fs, HeadingSpacing), dim,
            TextAlign.Left));
        return y + height;
    }

    private double Divider(string name, double y, double gap)
    {
        y += DividerSpace * gap;
        elements.Add(new CardBox(name, new CardRect(Left, y, CardMetrics.InnerWidth, CardMetrics.DividerHeight), CardColors.Divider));
        return y + CardMetrics.DividerHeight + DividerSpace * gap;
    }

    private double Rows(IReadOnlyList<DataRow> rows, double y, double height)
    {
        double nameWidth = Whole((comparing ? CompareNameShare : NameShare) * CardMetrics.InnerWidth);
        double valueWidth = comparing ? Whole(CompareValueShare * CardMetrics.InnerWidth) : CardMetrics.InnerWidth - nameWidth;
        double compareX = Left + nameWidth + valueWidth + metrics.Units(1);
        foreach (DataRow row in rows)
        {
            string name = "Driving." + row.Key;
            elements.Add(new CardText(
                name + ".Name", new CardRect(Left, y, nameWidth, height), row.Label, new TextStyle(CardFont.Body, 0.9 * Fs), dim,
                TextAlign.Left, AutoShrink: true));
            elements.Add(new CardText(
                name + ".Value", new CardRect(Left + nameWidth, y, valueWidth, height), CardLayout.RowText(row),
                new TextStyle(CardFont.Body, 0.95 * Fs), primary, TextAlign.Right, AutoShrink: true, Rich: true));
            if (comparing && row.Compare is { } compared)
            {
                elements.Add(new CardText(
                    name + ".Compare", new CardRect(compareX, y, Right - compareX, height), compared, new TextStyle(CardFont.Body, 0.95 * Fs),
                    CardColors.CompareText, TextAlign.Right, AutoShrink: true));
            }

            y += height;
        }

        return y;
    }

    private double Chips(double y, double height, double lineGap)
    {
        var style = ChipStyle(metrics);
        foreach ((GearChip chip, string text, int line, double x, double width) in chips)
        {
            var rect = new CardRect(Left + x, y + line * (height + lineGap), width, height);
            elements.Add(new CardBox("Driving.Gear." + chip.Label, rect, CardColors.Pill));
            elements.Add(new CardText($"Driving.Gear.{chip.Label}.Label", rect, text, style, primary, TextAlign.Center, Rich: true));
        }

        return ChipLines == 0 ? y : y + ChipLines * height + (ChipLines - 1) * lineGap;
    }

    /// <summary>"2H 31", then " → N" in the accent color for a preview and " · N" in the compare color while comparing.</summary>
    public static string ChipText(GearChip chip) =>
        $"{chip.Label} {chip.Value}"
        + (chip.Preview is { } preview ? $" {CardLayout.Arrow} <{CardColors.Accent.Hex}>{preview}</color>" : "")
        + (chip.Compare is { } compared ? $" · <{CardColors.CompareText.Hex}>{compared}</color>" : "");

    private static TextStyle ChipStyle(CardMetrics metrics) => new(CardFont.Body, 0.85 * metrics.Fs);

    // Chips run left to right, 0.4 fs apart, and a chip that would pass the inner width starts a new line.
    private static List<PlacedChip> Wrap(
        IReadOnlyList<GearChip> gears, CardMetrics metrics, Func<string, TextStyle, double> measure)
    {
        var placed = new List<PlacedChip>();
        int line = 0;
        double x = 0;
        foreach (GearChip chip in gears)
        {
            string text = ChipText(chip);
            double width = Math.Ceiling(measure(text, ChipStyle(metrics)) + 0.8 * metrics.Fs);
            if (x > 0 && x + width > CardMetrics.InnerWidth)
            {
                line++;
                x = 0;
            }

            placed.Add(new PlacedChip(chip, text, line, x, width));
            x += width + 0.4 * metrics.Fs;
        }

        return placed;
    }

    private static double Whole(double value) => Math.Round(value, MidpointRounding.AwayFromZero);

    /// <summary>A gear chip's text and place: its line, and its x from the inner area's left edge.</summary>
    private readonly record struct PlacedChip(GearChip Chip, string Text, int Line, double X, double Width);
}
