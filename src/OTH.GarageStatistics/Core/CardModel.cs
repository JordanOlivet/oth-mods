using System;
using System.Collections.Generic;
using System.Globalization;

namespace OTH.GarageStatistics.Core;

internal enum CardTab
{
    Performance,
    Driving,
}

/// <summary>One of the five bars: its key names its objects ("Bar.TopSpeed.Value"), its label is shown.</summary>
internal sealed record BarRow(string Key, string Label, int Value);

/// <summary>One technical data row of the Performance tab.</summary>
internal sealed record DataRow(string Key, string Label, string Value);

/// <summary>What the card shows for one car, before any layout (spec 4.5, 4.7).</summary>
internal sealed record CardModel
{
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

    public CardTab Tab { get; init; }
}

internal static class CardModels
{
    public const string StockSuffix = " (stock)";

    /// <summary>The model of a sanitized spec on the scale; the name already carries " (stock)" when it should.</summary>
    public static CardModel Of(CarSpec spec, StatScale scale, DisplayFormat format, string name, int? damagePercent, bool previewPossible)
    {
        PhysicalStats stats = PhysicalStatsCalculator.Compute(spec);
        PerformanceBars bars = scale.Bars(stats);
        return new CardModel
        {
            CarName = name,
            PerformanceIndex = bars.PerformanceIndex,
            ClassLetter = bars.ClassLetter,
            Bars =
            [
                new("TopSpeed", "Top Speed", bars.TopSpeed),
                new("Acceleration", "Acceleration", bars.Acceleration),
                new("Climbing", "Climbing", bars.Climbing),
                new("Handling", "Handling", bars.Handling),
                new("Offroad", "Off-road", bars.Offroad),
            ],
            Rows =
            [
                new("Power", "Power", format.Power(stats.PeakPowerKw)),
                new("Torque", "Torque", format.Torque(stats.PeakTorqueNm)),
                new("Weight", "Weight", format.Weight(spec.MassKg)),
                new("Drivetrain", "Drivetrain", DisplayFormat.Drivetrain(spec.Drive, spec.LowRangeRatio is not null, shortForm: false)),
                new("Gears", "Gears", spec.ForwardGearRatios.Count.ToString(CultureInfo.InvariantCulture)),
                new("Tires", "Tires", DisplayFormat.Tires(stats.WheelDiameterM)),
            ],
            SkidPlates = spec.HasUnderbodyProtection,
            WaterResistant = spec.HasWaterResistance,
            DamagePercent = damagePercent,
            PreviewPossible = previewPossible,
        };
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
    public static string Line(int percent) => $"Damage: {DisplayFormat.Minus}{percent.ToString(CultureInfo.InvariantCulture)}% torque";
}
