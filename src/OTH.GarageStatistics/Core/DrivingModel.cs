using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// One gear chip of the Driving tab (spec 4.8): its label ("2H") and its speed's number without unit. <paramref name="Preview"/>
/// is the number after the previewed part, null when there is none or it reads the same; <paramref name="Compare"/> the
/// compared car's number for the same label, null when not comparing or that car has no such gear.
/// </summary>
internal sealed record GearChip(string Label, string Value, string? Preview = null, string? Compare = null);

/// <summary>What the side-view schematic draws (spec 4.8): the geometry in metres as read, before its clamps, and its texts.</summary>
internal sealed record SchematicModel
{
    /// <summary>The car drawn, whose picture <see cref="Silhouette"/> describes.</summary>
    public string CarId { get; init; } = "";

    /// <summary>The car's side view, null to draw a box on wheels in its place.</summary>
    public Silhouette? Silhouette { get; init; }

    public double WheelbaseM { get; init; } = double.NaN;

    public double WheelRadiusM { get; init; } = double.NaN;

    public double CogHeightM { get; init; } = double.NaN;

    /// <summary>The center of gravity's distance ahead of the rear axle.</summary>
    public double CogToRearAxleM { get; init; } = double.NaN;

    /// <summary>The CoG height after the previewed part, null when the part does not change it.</summary>
    public double? PreviewCogHeightM { get; init; }

    public string HeightText { get; init; } = DisplayFormat.Unknown;

    /// <summary>With <see cref="PreviewCogHeightM"/> only.</summary>
    public string? PreviewHeightText { get; init; }

    /// <summary>"F 52% / R 48%".</summary>
    public string WeightSplit { get; init; } = DisplayFormat.Unknown;
}

/// <summary>The Driving tab's body (spec 4.8), before any layout.</summary>
internal sealed record DrivingModel
{
    public SchematicModel Schematic { get; init; } = new();

    /// <summary>Side, uphill and downhill, under the tip-over heading.</summary>
    public IReadOnlyList<DataRow> TipRows { get; init; } = [];

    /// <summary>"MAX SPEED PER GEAR (km/h)", the unit left out when the first gear's speed has none.</summary>
    public string GearHeading { get; init; } = CardTexts.English.GearHeading;

    /// <summary>Low range first, when the car has one, then high range.</summary>
    public IReadOnlyList<GearChip> Gears { get; init; } = [];

    /// <summary>Ground clearance, tires, drivetrain, the two differentials, turning radius, winch.</summary>
    public IReadOnlyList<DataRow> Rows { get; init; } = [];
}

internal static class DrivingModels
{
    // A lift moves the CoG by centimetres; a smaller difference is the arithmetic's, not a part's.
    private const double SameHeightM = 1e-6;

    /// <summary>
    /// The Driving tab of a sanitized spec. <paramref name="preview"/> is the car after a highlighted part, null without one;
    /// <paramref name="compare"/> the compared car, null when not comparing, which also gives the drivetrain its short form.
    /// Every preview takes the neutral tone: no Driving row is better one way (spec 4.8, 6.10).
    /// </summary>
    public static DrivingModel Of(
        CarSpec spec, PhysicalStats stats, DisplayFormat format, (CarSpec Spec, PhysicalStats Stats)? preview,
        (CarSpec Spec, PhysicalStats Stats)? compare)
    {
        bool shortForm = compare is not null;
        DataRow[] tips = TipRows(stats, format);
        DataRow[] rows = Rows(spec, stats, format, shortForm);
        GearChip[] gears = [.. stats.GearSpeeds.Select(speed => new GearChip(speed.Label, format.SpeedNumber(speed.Kmh)))];
        var schematic = new SchematicModel
        {
            WheelbaseM = spec.WheelbaseM,
            WheelRadiusM = spec.WheelRadiusM,
            CogHeightM = spec.CogHeightM,
            CogToRearAxleM = spec.CogToRearAxleM,
            HeightText = format.Length(spec.CogHeightM),
            WeightSplit = format.WeightSplit(stats.FrontWeightPercent),
        };
        if (preview is { } after)
        {
            tips = [.. tips.Zip(TipRows(after.Stats, format), (row, next) => next.Value == row.Value ? row : row with { Preview = next.Value })];
            rows = [.. rows.Zip(Rows(after.Spec, after.Stats, format, shortForm), (row, next) => next.Value == row.Value ? row : row with { Preview = next.Value })];
            Dictionary<string, string> speeds = Numbers(after.Stats, format);
            gears = [.. gears.Select(chip => speeds.TryGetValue(chip.Label, out string? next) && next != chip.Value ? chip with { Preview = next } : chip)];
            if (Math.Abs(after.Spec.CogHeightM - spec.CogHeightM) > SameHeightM)
            {
                schematic = schematic with { PreviewCogHeightM = after.Spec.CogHeightM, PreviewHeightText = format.Length(after.Spec.CogHeightM) };
            }
        }

        if (compare is { } compared)
        {
            tips = [.. tips.Zip(TipRows(compared.Stats, format), WithCompare)];
            rows = [.. rows.Zip(Rows(compared.Spec, compared.Stats, format, shortForm), WithCompare)];
            Dictionary<string, string> speeds = Numbers(compared.Stats, format);
            gears = [.. gears.Select(chip => speeds.TryGetValue(chip.Label, out string? other) ? chip with { Compare = other } : chip)];
        }

        bool unit = stats.GearSpeeds.Count > 0 && format.SpeedNumber(stats.GearSpeeds[0].Kmh) != DisplayFormat.Unknown;
        return new DrivingModel
        {
            Schematic = schematic,
            TipRows = tips,
            GearHeading = unit ? $"{format.Texts.GearHeading} ({format.SpeedUnit})" : format.Texts.GearHeading,
            Gears = gears,
            Rows = rows,
        };
    }

    private static DataRow[] TipRows(PhysicalStats stats, DisplayFormat format) =>
    [
        new("TipSide", format.Texts.TipSide, format.Angle(stats.TipSideDeg)),
        new("TipUphill", format.Texts.TipUphill, format.Angle(stats.TipUphillDeg)),
        new("TipDownhill", format.Texts.TipDownhill, format.Angle(stats.TipDownhillDeg)),
    ];

    private static DataRow[] Rows(CarSpec spec, PhysicalStats stats, DisplayFormat format, bool shortForm) =>
    [
        new("GroundClearance", format.Texts.GroundClearance, format.Length(stats.GroundClearanceM)),
        new("Tires", format.Texts.Tires, format.TiresWithWidth(stats.WheelDiameterM, spec.TireWidthM)),
        new("Drivetrain", format.Texts.Drivetrain, format.Drivetrain(spec.Drive, spec.LowRangeRatio is not null, shortForm)),
        new("CenterDiff", format.Texts.CenterDifferential, format.Differential(spec.CenterDifferential)),
        new("InterAxleDiff", format.Texts.InterAxleDifferential, format.Differential(spec.InterAxleDifferential)),
        new("TurningRadius", format.Texts.TurningRadius, format.TurningRadius(stats.TurningRadiusM)),
        new("Winch", format.Texts.Winch, format.Winch(spec.WinchMaxTensionN, spec.WinchRangeM)),
    ];

    private static DataRow WithCompare(DataRow row, DataRow other) => row with { Compare = other.Value };

    private static Dictionary<string, string> Numbers(PhysicalStats stats, DisplayFormat format) =>
        stats.GearSpeeds.ToDictionary(speed => speed.Label, speed => format.SpeedNumber(speed.Kmh), StringComparer.Ordinal);
}
