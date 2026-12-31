using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OTH.GarageStatistics.Core;

internal enum CardTab
{
    Performance,
    Driving,
}

/// <summary>
/// One of the five bars: its key names its objects ("Bar.TopSpeed.Value"), its label is shown. <paramref name="Preview"/>
/// is the value after the previewed part, null when there is no preview or it is the same. <paramref name="Compare"/>
/// is the compared car's value, null when not comparing.
/// </summary>
internal sealed record BarRow(string Key, string Label, int Value, int? Preview = null, int? Compare = null);

/// <summary>
/// One technical data row of the Performance tab. <paramref name="Preview"/> is the text after the previewed part, null
/// when there is no preview or it reads the same; <paramref name="Tone"/> says whether it is better or worse.
/// <paramref name="Compare"/> is the compared car's text, null when not comparing.
/// </summary>
internal sealed record DataRow(
    string Key, string Label, string Value, string? Preview = null, RowTone Tone = RowTone.Neutral, string? Compare = null);

/// <summary>The car the card compares with (F7): its name, with its stock suffix when it is shown so, its index and class.</summary>
internal sealed record CompareCar(string Name, int PerformanceIndex, char ClassLetter);

/// <summary>What the card shows for one car, before any layout (spec 4.5, 4.7).</summary>
internal sealed record CardModel
{
    /// <summary>The words of the card's language.</summary>
    public CardTexts Texts { get; init; } = CardTexts.English;

    public string CarName { get; init; } = "";

    public int PerformanceIndex { get; init; }

    public char ClassLetter { get; init; }

    public IReadOnlyList<BarRow> Bars { get; init; } = [];

    public IReadOnlyList<DataRow> Rows { get; init; } = [];

    public bool SkidPlates { get; init; }

    public bool WaterResistant { get; init; }

    /// <summary>The torque the damage takes, in percent; null when no damage line shows.</summary>
    public int? DamagePercent { get; init; }

    /// <summary>A part preview can show for this car: the bars keep a column for the change.</summary>
    public bool PreviewPossible { get; init; }

    /// <summary>The performance index after the previewed part, null when there is no preview or it is the same.</summary>
    public int? PreviewPerformanceIndex { get; init; }

    /// <summary>The class after the previewed part; with <see cref="PreviewPerformanceIndex"/> only.</summary>
    public char? PreviewClassLetter { get; init; }

    /// <summary>The highlighted part's effect cannot be computed: the card says "effect unknown".</summary>
    public bool EffectUnknown { get; init; }

    public CardTab Tab { get; init; }

    /// <summary>The car compared with, null when not comparing.</summary>
    public CompareCar? Compare { get; init; }

    /// <summary>The shown car is itself the one the others are compared with: the card says so, with no compared column.</summary>
    public bool IsComparedCar { get; init; }

    /// <summary>The Driving tab's body (spec 4.8).</summary>
    public DrivingModel Driving { get; init; } = new();

    /// <summary>The control hints of the footer, left to right; none hides the footer (spec 4.10).</summary>
    public IReadOnlyList<FooterHint> Hints { get; init; } = [];
}

internal static class CardModels
{
    /// <summary>
    /// The model of a sanitized spec on the scale; the name already carries " (stock)" when it should.
    /// <paramref name="preview"/> is the sanitized car after a highlighted part, null without one; the badges are its own.
    /// <paramref name="compare"/> is the sanitized car compared with and its name, null when not comparing; the
    /// drivetrain then takes its short form (spec 4.7).
    /// </summary>
    public static CardModel Of(
        CarSpec spec, StatScale scale, DisplayFormat format, string name, int? damagePercent, bool previewPossible,
        CarSpec? preview, bool effectUnknown, (CarSpec Spec, string Name)? compare = null)
    {
        bool shortForm = compare is not null;
        PhysicalStats stats = PhysicalStatsCalculator.Compute(spec);
        PerformanceBars bars = scale.Bars(stats);
        CardTexts texts = format.Texts;
        BarRow[] barRows = Bars(bars, texts);
        DataRow[] rows = Rows(spec, stats, format, shortForm);
        PhysicalStats? previewStats = preview is null ? null : PhysicalStatsCalculator.Compute(preview);
        PhysicalStats? compareStats = compare is null ? null : PhysicalStatsCalculator.Compute(compare.Value.Spec);
        DrivingModel driving = DrivingModels.Of(
            spec, stats, format, preview is null ? null : (preview, previewStats!), compare is null ? null : (compare.Value.Spec, compareStats!));
        CompareCar? compareCar = null;
        if (compare is { } compared && compareStats is not null)
        {
            PerformanceBars compareBars = scale.Bars(compareStats);
            BarRow[] compareBarRows = Bars(compareBars, texts);
            DataRow[] compareRows = Rows(compared.Spec, compareStats, format, shortForm);
            barRows = [.. barRows.Select((bar, index) => bar with { Compare = compareBarRows[index].Value })];
            rows = [.. rows.Select((row, index) => row with { Compare = compareRows[index].Value })];
            compareCar = new CompareCar(compared.Name, compareBars.PerformanceIndex, compareBars.ClassLetter);
        }

        CarSpec badges = preview ?? spec;
        var model = new CardModel
        {
            Texts = texts,
            CarName = name,
            PerformanceIndex = bars.PerformanceIndex,
            ClassLetter = bars.ClassLetter,
            Bars = barRows,
            Rows = rows,
            SkidPlates = badges.HasUnderbodyProtection,
            WaterResistant = badges.HasWaterResistance,
            DamagePercent = damagePercent,
            PreviewPossible = previewPossible,
            EffectUnknown = effectUnknown,
            Compare = compareCar,
            Driving = driving,
        };
        if (preview is null || previewStats is null)
        {
            return model;
        }

        PerformanceBars previewBars = scale.Bars(previewStats);
        BarRow[] previewBarRows = Bars(previewBars, texts);
        DataRow[] previewRows = Rows(preview, previewStats, format, shortForm);
        bool indexChanged = previewBars.PerformanceIndex != bars.PerformanceIndex;
        return model with
        {
            Bars = [.. barRows.Select((bar, index) => previewBarRows[index].Value == bar.Value ? bar : bar with { Preview = previewBarRows[index].Value })],
            Rows = [.. rows.Select((row, index) => WithPreview(row, previewRows[index].Value))],
            PreviewPerformanceIndex = indexChanged ? previewBars.PerformanceIndex : null,
            PreviewClassLetter = indexChanged ? previewBars.ClassLetter : null,
        };
    }

    private static BarRow[] Bars(PerformanceBars bars, CardTexts texts) =>
    [
        new("TopSpeed", texts.TopSpeed, bars.TopSpeed),
        new("Acceleration", texts.Acceleration, bars.Acceleration),
        new("Climbing", texts.Climbing, bars.Climbing),
        new("Handling", texts.Handling, bars.Handling),
        new("Offroad", texts.Offroad, bars.Offroad),
    ];

    private static DataRow[] Rows(CarSpec spec, PhysicalStats stats, DisplayFormat format, bool shortForm) =>
    [
        new("Power", format.Texts.Power, format.Power(stats.PeakPowerKw)),
        new("Torque", format.Texts.Torque, format.Torque(stats.PeakTorqueNm)),
        new("Weight", format.Texts.Weight, format.Weight(spec.MassKg)),
        new("Drivetrain", format.Texts.Drivetrain, format.Drivetrain(spec.Drive, spec.LowRangeRatio is not null, shortForm)),
        new("Gears", format.Texts.Gears, spec.ForwardGearRatios.Count.ToString(CultureInfo.InvariantCulture)),
        new("Tires", format.Texts.Tires, format.Tires(stats.WheelDiameterM)),
    ];

    private static DataRow WithPreview(DataRow row, string preview)
    {
        if (preview == row.Value)
        {
            return row;
        }

        RowDirection direction = row.Key switch
        {
            "Power" or "Torque" => RowDirection.Higher,
            "Weight" => RowDirection.Lower,
            _ => RowDirection.None,
        };
        return row with { Preview = preview, Tone = RowTones.Of(direction, row.Value, preview) };
    }
}

/// <summary>The damage rules of spec 6.8 that need no game object.</summary>
internal static class CarDamage
{
    /// <summary>Under this torque multiplier the live engine is read with its undamaged caps.</summary>
    public const double UndamagedCapsBelow = 0.999;

    /// <summary>The damage share the game's torque curve is evaluated at, 0..1.</summary>
    public static double Share(double damageAmount, double maxDamageAmount) =>
        Math.Clamp(damageAmount / maxDamageAmount, 0, 1);

    /// <summary>The torque lost in whole percent, null when the line does not show (no loss, or under 1 %).</summary>
    public static int? LostTorquePercent(double torqueMultiplier)
    {
        if (!double.IsFinite(torqueMultiplier) || torqueMultiplier >= 1)
        {
            return null;
        }

        int percent = (int)Math.Round((1 - torqueMultiplier) * 100, MidpointRounding.AwayFromZero);
        return percent >= 1 ? percent : null;
    }

    /// <summary>"Damage: −X% torque".</summary>
    public static string Line(int percent, CardTexts texts) =>
        texts.Damage(DisplayFormat.Minus + percent.ToString(CultureInfo.InvariantCulture));
}
