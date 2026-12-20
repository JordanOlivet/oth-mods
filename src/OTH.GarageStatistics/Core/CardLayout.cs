using System;
using System.Collections.Generic;
using System.Globalization;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// Places the card's header and Performance tab (spec 4.4, 4.5, 4.7) as a display list. Text widths come from the
/// game's fonts through <c>measure</c>, so the layout itself needs no game object.
/// </summary>
internal sealed class CardLayout
{
    public const string PerformanceTab = "PERFORMANCE";
    public const string DrivingTab = "DRIVING";
    public const string SkidPlates = "Skid plates";
    public const string WaterResistant = "Water resistant";
    public const string EffectUnknown = "effect unknown";
    public const string Arrow = "→";

    private const double Left = CardMetrics.Padding;
    private const double Right = CardMetrics.Padding + CardMetrics.InnerWidth;
    private const double TabSpacing = 3;
    private const double TabGap = 6;
    private const double NameRightMargin = 34;
    private const double BadgeGap = 8;
    private const double ColumnGap = 6;
    private const double BarNameShare = 0.3;
    private const double TrackX = 170;
    private const double TrackLeftOfValue = 8;
    private const double MinTrackWidth = 60;
    private const double MinTrackHeight = 8;
    private const double DataNameShare = 0.38;
    private const double MinFitScale = 0.78;
    private const double MinPreviewSegment = 2;

    private readonly CardMetrics metrics;
    private readonly Rgba primary;
    private readonly Rgba dim;
    private readonly Func<string, TextStyle, double> measure;
    private readonly List<CardElement> elements = [];

    private CardLayout(CardMetrics metrics, Rgba primary, Func<string, TextStyle, double> measure)
    {
        this.metrics = metrics;
        this.primary = primary;
        dim = CardColors.Dim(primary);
        this.measure = measure;
    }

    private double Fs => metrics.Fs;

    /// <summary>The display list of a model; <paramref name="primary"/> is the game's body text color.</summary>
    public static CardDisplay Build(CardModel model, CardMetrics metrics, Rgba primary, Func<string, TextStyle, double> measure)
    {
        var layout = new CardLayout(metrics, primary, measure);
        layout.Header(model);
        double bottom = layout.PerformanceBody(model, CardMetrics.Padding + metrics.Header + metrics.Gap);
        return new CardDisplay(layout.elements, Math.Min(CardMetrics.MaxHeight, bottom + CardMetrics.Padding));
    }

    /// <summary>The share the rows and gaps keep when they need more room than the card has: 0.78..1.</summary>
    public static double FitScale(double need, double room) =>
        need > room && need > 0 ? Math.Clamp(room / need, MinFitScale, 1) : 1;

    private void Header(CardModel model)
    {
        var tabStyle = new TextStyle(CardFont.Title, 0.78 * Fs, TabSpacing);
        double x = Left;
        foreach ((string label, CardTab tab) in new[] { (PerformanceTab, CardTab.Performance), (DrivingTab, CardTab.Driving) })
        {
            bool active = model.Tab == tab;
            double width = Math.Ceiling(measure(label, tabStyle) + Fs);
            var rect = new CardRect(x, CardMetrics.Padding, width, metrics.TitleBand - 2);
            string name = "Tab." + tab;
            elements.Add(new CardBox(name, rect, active ? CardColors.Accent : CardColors.InactiveTab));
            elements.Add(new CardText(name + ".Label", rect, label, tabStyle, active ? CardColors.Ink : primary, TextAlign.Center));
            x += width + TabGap;
        }

        double piWidth = metrics.Units(3.4);
        double badgeSize = metrics.Units(1.9);
        double piX = Right - piWidth;
        double badgeX = piX - BadgeGap - badgeSize;
        double badgeY = CardMetrics.Padding + (metrics.Header - badgeSize) / 2;
        double nameWidth = badgeX - NameRightMargin;
        if (model.PreviewPerformanceIndex is { } previewIndex)
        {
            double changeWidth = metrics.Units(5);
            nameWidth -= changeWidth + BadgeGap;
            string change = DisplayFormat.Delta(previewIndex - model.PerformanceIndex)
                + (model.PreviewClassLetter is { } letter && letter != model.ClassLetter ? $" {Arrow} {letter}" : "");
            elements.Add(new CardText(
                "Header.PIChange", new CardRect(badgeX - BadgeGap - changeWidth, badgeY, changeWidth, badgeSize), change,
                new TextStyle(CardFont.Title, Fs), previewIndex > model.PerformanceIndex ? CardColors.GainText : CardColors.LossText,
                TextAlign.Right));
        }

        elements.Add(new CardText(
            "Header.Name",
            new CardRect(Left, CardMetrics.Padding + metrics.TitleBand, nameWidth, metrics.NameBand),
            model.CarName, new TextStyle(CardFont.Title, 1.3 * Fs), primary, TextAlign.Left));
        var badge = new CardRect(badgeX, badgeY, badgeSize, badgeSize);
        elements.Add(new CardBox("Header.Class", badge, CardColors.Accent));
        elements.Add(new CardText(
            "Header.Class.Letter", badge, model.ClassLetter.ToString(), new TextStyle(CardFont.Title, 1.3 * Fs), CardColors.Ink, TextAlign.Center));
        elements.Add(new CardText(
            "Header.PI", new CardRect(piX, badgeY, piWidth, badgeSize), Number(model.PerformanceIndex),
            new TextStyle(CardFont.Title, 1.55 * Fs), primary, TextAlign.Right));
    }

    private double PerformanceBody(CardModel model, double top)
    {
        bool badges = model.SkidPlates || model.WaterResistant;
        double need = model.Bars.Count * metrics.BarRow + 1.4 * metrics.Gap + CardMetrics.DividerHeight
            + model.Rows.Count * metrics.SpecRow
            + (model.EffectUnknown ? 0.6 * metrics.Gap + metrics.SpecRow : 0)
            + (badges ? 0.6 * metrics.Gap + metrics.PillHeight : 0)
            + (model.DamagePercent is null ? 0 : 0.6 * metrics.Gap + metrics.SpecRow);
        double scale = FitScale(need, CardMetrics.MaxHeight - (2 * CardMetrics.Padding + metrics.Header + metrics.Gap));
        double barRow = metrics.BarRow * scale;
        double specRow = metrics.SpecRow * scale;
        double gap = metrics.Gap * scale;

        double y = top;
        foreach (BarRow bar in model.Bars)
        {
            Bar(bar, y, barRow, model.PreviewPossible);
            y += barRow;
        }

        y += 0.7 * gap;
        elements.Add(new CardBox("Divider.Performance", new CardRect(Left, y, CardMetrics.InnerWidth, CardMetrics.DividerHeight), CardColors.Divider));
        y += CardMetrics.DividerHeight + 0.7 * gap;

        double nameWidth = Math.Round(DataNameShare * CardMetrics.InnerWidth, MidpointRounding.AwayFromZero);
        foreach (DataRow row in model.Rows)
        {
            elements.Add(new CardText(
                $"Row.{row.Key}.Name", new CardRect(Left, y, nameWidth, specRow), row.Label,
                new TextStyle(CardFont.Body, 0.9 * Fs), dim, TextAlign.Left, AutoShrink: true));
            elements.Add(new CardText(
                $"Row.{row.Key}.Value", new CardRect(Left + nameWidth, y, CardMetrics.InnerWidth - nameWidth, specRow), RowText(row),
                new TextStyle(CardFont.Body, 0.95 * Fs), primary, TextAlign.Right, AutoShrink: true, Rich: true));
            y += specRow;
        }

        if (model.EffectUnknown)
        {
            y += 0.6 * gap;
            elements.Add(new CardText(
                "Notice.EffectUnknown", new CardRect(Left, y, CardMetrics.InnerWidth, specRow), EffectUnknown,
                new TextStyle(CardFont.Body, 0.9 * Fs), CardColors.Accent, TextAlign.Left));
            y += specRow;
        }

        if (badges)
        {
            y += 0.6 * gap;
            Badges(model, y, metrics.PillHeight * scale);
            y += metrics.PillHeight * scale;
        }

        if (model.DamagePercent is { } damage)
        {
            y += 0.6 * gap;
            elements.Add(new CardText(
                "Damage", new CardRect(Left, y, CardMetrics.InnerWidth, specRow), CarDamage.Line(damage),
                new TextStyle(CardFont.Body, 0.9 * Fs), CardColors.LossFill, TextAlign.Left));
            y += specRow;
        }

        return y;
    }

    private void Bar(BarRow bar, double y, double height, bool previewPossible)
    {
        var numberStyle = new TextStyle(CardFont.Body, 0.95 * Fs);
        string name = "Bar." + bar.Key;
        elements.Add(new CardText(
            name + ".Name", new CardRect(Left, y, Math.Round(BarNameShare * CardMetrics.InnerWidth, MidpointRounding.AwayFromZero), height),
            bar.Label, numberStyle, primary, TextAlign.Left));

        double right = Right;
        if (previewPossible)
        {
            double changeWidth = metrics.Units(2.4);
            right -= changeWidth + ColumnGap;
            if (bar.Preview is { } preview)
            {
                elements.Add(new CardText(
                    name + ".Change", new CardRect(Right - changeWidth, y, changeWidth, height), DisplayFormat.Delta(preview - bar.Value),
                    new TextStyle(CardFont.Body, 0.9 * Fs), preview > bar.Value ? CardColors.GainText : CardColors.LossText, TextAlign.Right));
            }
        }

        double valueWidth = metrics.Units(2.2);
        double valueX = right - valueWidth;
        elements.Add(new CardText(name + ".Value", new CardRect(valueX, y, valueWidth, height), Number(bar.Value), numberStyle, primary, TextAlign.Right));

        double trackHeight = Math.Max(MinTrackHeight, 0.5 * Fs);
        double trackWidth = Math.Max(MinTrackWidth, valueX - Left - TrackLeftOfValue - TrackX);
        double trackY = y + (height - trackHeight) / 2;
        elements.Add(new CardBox(name + ".Track", new CardRect(Left + TrackX, trackY, trackWidth, trackHeight), CardColors.BarTrack));
        int low = Math.Min(bar.Value, bar.Preview ?? bar.Value);
        double fill = trackWidth * Math.Clamp(low, 0, 100) / 100;
        if (fill > 0)
        {
            elements.Add(new CardBox(name + ".Fill", new CardRect(Left + TrackX, trackY, fill, trackHeight), primary));
        }

        if (bar.Preview is { } previewValue)
        {
            double high = trackWidth * Math.Clamp(Math.Max(bar.Value, previewValue), 0, 100) / 100;
            elements.Add(new CardBox(
                name + ".Preview", new CardRect(Left + TrackX + fill, trackY, Math.Max(MinPreviewSegment, high - fill), trackHeight),
                previewValue > bar.Value ? CardColors.GainFill : CardColors.LossFill));
        }
    }

    /// <summary>A data row's value, then " → " and its preview in the preview's tone when one differs (spec 4.7, 6.10).</summary>
    private static string RowText(DataRow row) => row.Preview is null
        ? row.Value
        : $"{row.Value} {Arrow} <{ToneColor(row.Tone).Hex}>{row.Preview}</color>";

    private void Badges(CardModel model, double y, double height)
    {
        var style = new TextStyle(CardFont.Body, 0.85 * Fs);
        double x = Left;
        foreach ((string key, string label, bool shown) in new[]
        {
            ("SkidPlates", SkidPlates, model.SkidPlates),
            ("WaterResistant", WaterResistant, model.WaterResistant),
        })
        {
            if (!shown)
            {
                continue;
            }

            double width = Math.Ceiling(measure(label, style) + Fs);
            var rect = new CardRect(x, y, width, height);
            elements.Add(new CardBox("Badge." + key, rect, CardColors.Pill));
            elements.Add(new CardText($"Badge.{key}.Label", rect, label, style, primary, TextAlign.Center));
            x += width + 0.5 * Fs;
        }
    }

    private static Rgba ToneColor(RowTone tone) => tone switch
    {
        RowTone.Gain => CardColors.GainText,
        RowTone.Loss => CardColors.LossText,
        _ => CardColors.Accent,
    };

    private static string Number(int value) => value.ToString(CultureInfo.InvariantCulture);
}
