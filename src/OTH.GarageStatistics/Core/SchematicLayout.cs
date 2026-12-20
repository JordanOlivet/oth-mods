using System;
using System.Collections.Generic;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// Places the Driving tab's side view (spec 4.8, F8): ground, body, cab, wheels, the CoG symbol and its dashed drop to the
/// ground, the height and weight split texts. The rear is on the left. Geometry is in metres until scaled into the area.
/// </summary>
internal static class SchematicLayout
{
    public const string FrontLabel = "FRONT →";

    private const double MinWheelbase = 0.5;
    private const double MaxWheelbase = 8;
    private const double DefaultWheelbase = 2.6;
    private const double MinRadius = 0.1;
    private const double MaxRadius = 1.2;
    private const double DefaultRadius = 0.4;
    private const double MinCogHeight = 0.05;
    private const double MaxCogHeight = 5;
    private const double DefaultCogHeight = 0.8;
    private const double MinCogToRearShare = -0.25;
    private const double MaxCogToRearShare = 1.25;
    private const double BodyBottomRadii = 1.1;
    private const double MinBeltRadii = 2.9;
    private const double BeltOverCogRadii = 0.5;
    private const double CabHeightRadii = 1.3;
    private const double CabStartShare = 0.1;
    private const double CabEndShare = 0.88;
    private const double RearOverhangShare = 0.28;
    private const double FrontOverhangShare = 0.3;
    private const double SideMargin = 12;
    private const double TopMargin = 10;
    private const double GroundFromBottom = 6;
    private const double GroundInset = 4;
    private const double GroundThickness = 2;
    private const double DashThickness = 2;
    private const double DashLength = 4;
    private const double DashGap = 3;
    private const double LabelOffset = 8;
    private const double HeightLabelWidth = 150;
    private const double SplitWidth = 170;
    private const double FrontFromRight = 112;
    private const double FrontWidth = 110;

    private static readonly Rgba Ground = Rgba.White(0.35);
    private static readonly Rgba Shell = Rgba.White(0.55);
    private static readonly Rgba Dash = Rgba.White(0.9);
    private static readonly Rgba PreviewSymbol = Rgba.White(0.5);

    /// <summary>The schematic's height: round(5.5 fs).</summary>
    public static double Height(CardMetrics metrics) => metrics.Units(5.5);

    /// <summary>Adds the schematic's elements, drawn in <paramref name="area"/>.</summary>
    public static void Place(SchematicModel model, CardRect area, CardMetrics metrics, Rgba primary, List<CardElement> elements)
    {
        double wheelbase = Clamped(model.WheelbaseM, MinWheelbase, MaxWheelbase, DefaultWheelbase);
        double radius = Clamped(model.WheelRadiusM, MinRadius, MaxRadius, DefaultRadius);
        double cog = Clamped(model.CogHeightM, MinCogHeight, MaxCogHeight, DefaultCogHeight);
        double? previewCog = model.PreviewCogHeightM is { } preview ? Clamped(preview, MinCogHeight, MaxCogHeight, DefaultCogHeight) : null;
        double toRear = Clamped(model.CogToRearAxleM, MinCogToRearShare * wheelbase, MaxCogToRearShare * wheelbase, wheelbase / 2);

        double belt = Math.Max(MinBeltRadii * radius, Math.Max(cog, previewCog ?? cog) + BeltOverCogRadii * radius);
        double cabTop = belt + CabHeightRadii * radius;
        double length = (RearOverhangShare + 1 + FrontOverhangShare) * wheelbase;
        double scale = Math.Min((area.Width - SideMargin) / length, (area.Height - TopMargin) / cabTop);
        double groundY = area.Y + area.Height - GroundFromBottom;
        double rearEnd = area.X + (area.Width - length * scale) / 2;
        double rearAxle = rearEnd + RearOverhangShare * wheelbase * scale;

        elements.Add(new CardBox(
            "Schematic.Ground", new CardRect(area.X + GroundInset, groundY - GroundThickness / 2, area.Width - 2 * GroundInset, GroundThickness),
            Ground));
        elements.Add(new CardShape(
            "Schematic.Body", new CardRect(rearEnd, groundY - belt * scale, length * scale, (belt - BodyBottomRadii * radius) * scale),
            DrawnSprite.Body, Shell));
        elements.Add(new CardShape(
            "Schematic.Cab",
            new CardRect(rearAxle + CabStartShare * wheelbase * scale, groundY - cabTop * scale, (CabEndShare - CabStartShare) * wheelbase * scale, CabHeightRadii * radius * scale),
            DrawnSprite.Cab, Shell));
        double wheel = 2 * radius * scale;
        foreach ((string name, double axle) in new[] { ("Rear", rearAxle), ("Front", rearAxle + wheelbase * scale) })
        {
            elements.Add(new CardShape("Schematic.Wheel." + name, new CardRect(axle - wheel / 2, groundY - wheel, wheel, wheel), DrawnSprite.Wheel, Rgba.White(1)));
        }

        double symbol = metrics.Units(1);
        double cogX = rearAxle + toRear * scale;
        double lineTop = groundY - (previewCog ?? cog) * scale + symbol / 2;
        Dashes(cogX, lineTop, groundY, elements);
        elements.Add(new CardShape("Schematic.Cog", Symbol(cogX, groundY - cog * scale, symbol), DrawnSprite.Cog, Rgba.White(1)));
        if (previewCog is { } previewHeight)
        {
            elements.Add(new CardShape("Schematic.Cog.Preview", Symbol(cogX, groundY - previewHeight * scale, symbol), DrawnSprite.Cog, PreviewSymbol));
        }

        var style = new TextStyle(CardFont.Body, 0.85 * metrics.Fs);
        double labelHeight = Math.Round(1.1 * symbol, MidpointRounding.AwayFromZero);
        double labelTop = Math.Min((lineTop + groundY - labelHeight) / 2, groundY - labelHeight);
        string height = model.PreviewHeightText is { } previewText
            ? $"{model.HeightText} {CardLayout.Arrow} <{CardColors.Accent.Hex}>{previewText}</color>"
            : model.HeightText;
        elements.Add(new CardText(
            "Schematic.Height", new CardRect(cogX + LabelOffset, labelTop, HeightLabelWidth, labelHeight), height, style, primary, TextAlign.Left,
            Rich: true));
        double topRow = metrics.Units(1.2);
        elements.Add(new CardText("Schematic.WeightSplit", new CardRect(area.X, area.Y, SplitWidth, topRow), model.WeightSplit, style, primary, TextAlign.Left));
        elements.Add(new CardText(
            "Schematic.Front", new CardRect(area.X + area.Width - FrontFromRight, area.Y, FrontWidth, topRow), FrontLabel, style, primary, TextAlign.Right));
    }

    private static void Dashes(double x, double top, double bottom, List<CardElement> elements)
    {
        int index = 0;
        for (double y = top; y < bottom; y += DashLength + DashGap)
        {
            elements.Add(new CardBox(
                $"Schematic.Dash.{index++}", new CardRect(x - DashThickness / 2, y, DashThickness, Math.Min(DashLength, bottom - y)), Dash));
        }
    }

    private static CardRect Symbol(double centerX, double centerY, double size) => new(centerX - size / 2, centerY - size / 2, size, size);

    private static double Clamped(double value, double min, double max, double fallback) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}
