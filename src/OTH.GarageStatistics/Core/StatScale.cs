using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>A closed range of a stat over the catalog.</summary>
internal readonly record struct StatRange(double Min, double Max)
{
    /// <summary>Where a value sits in the range, 0..1 (spec 6.10): 0 for NaN, 1 when the range is empty.</summary>
    public double Normalize(double value)
    {
        if (double.IsNaN(value))
        {
            return 0;
        }

        if (Max <= Min)
        {
            return 1;
        }

        double share = (value - Min) / (Max - Min);
        return double.IsNaN(share) ? 0 : Math.Clamp(share, 0, 1);
    }

    /// <summary>The 0..100 score of a value in the range.</summary>
    public int Score(double value) => (int)Math.Round(Normalize(value) * 100, MidpointRounding.AwayFromZero);

    /// <summary>The range of the finite values; an empty sequence gives 0..0.</summary>
    public static StatRange Over(IEnumerable<double> values)
    {
        double min = double.PositiveInfinity, max = double.NegativeInfinity;
        foreach (double value in values.Where(double.IsFinite))
        {
            min = Math.Min(min, value);
            max = Math.Max(max, value);
        }

        return double.IsPositiveInfinity(min) ? new StatRange(0, 0) : new StatRange(min, max);
    }
}

/// <summary>A car's stats with its catalog stock form and its maxed form, the scale's two inputs.</summary>
internal readonly record struct ScaleSample(PhysicalStats Stock, PhysicalStats Maxed)
{
    /// <summary>The sample of a stock car and the delta of its best parts, each sanitized before its stats.</summary>
    public static ScaleSample Of(CarSpec stock, SpecDelta maxed, ICollection<string> fixes)
    {
        CarSpec sanitizedStock = SpecSanitizer.Sanitize(stock, fixes);
        CarSpec sanitizedMaxed = SpecSanitizer.Sanitize(maxed.ApplyTo(stock), fixes);
        return new ScaleSample(PhysicalStatsCalculator.Compute(sanitizedStock), PhysicalStatsCalculator.Compute(sanitizedMaxed));
    }
}

/// <summary>
/// The scale every car's bars share (spec 6.10), built once per session from the stock and maxed form of every
/// catalog car. The sub-ranges place the parts of the handling and off-road scores; the bar ranges start at three
/// quarters of the weakest stock car, so no stock car sits at zero.
/// </summary>
internal sealed record StatScale
{
    private const double BarFloorShareOfStockMin = 0.75;

    public StatRange LateralGrip { get; init; }

    public StatRange StaticStabilityFactor { get; init; }

    public StatRange GroundClearance { get; init; }

    public StatRange WheelDiameter { get; init; }

    public StatRange SuspensionTravel { get; init; }

    public StatRange TopSpeed { get; init; }

    public StatRange PowerToWeight { get; init; }

    public StatRange ClimbAngle { get; init; }

    public StatRange Handling { get; init; }

    public StatRange Offroad { get; init; }

    /// <summary>The scale of the given cars; null when there is none.</summary>
    public static StatScale? Build(IReadOnlyCollection<ScaleSample> samples)
    {
        if (samples.Count == 0)
        {
            return null;
        }

        PhysicalStats[] stock = [.. samples.Select(sample => sample.Stock)];
        PhysicalStats[] all = [.. stock, .. samples.Select(sample => sample.Maxed)];
        var scale = new StatScale
        {
            LateralGrip = StatRange.Over(all.Select(stats => stats.LateralGrip)),
            StaticStabilityFactor = StatRange.Over(all.Select(stats => stats.StaticStabilityFactor)),
            GroundClearance = StatRange.Over(all.Select(stats => stats.GroundClearanceM)),
            WheelDiameter = StatRange.Over(all.Select(stats => stats.WheelDiameterM)),
            SuspensionTravel = StatRange.Over(all.Select(stats => stats.SuspensionTravelM)),
        };
        return scale with
        {
            TopSpeed = BarRange(stock, all, stats => stats.TopSpeedKmh),
            PowerToWeight = BarRange(stock, all, stats => stats.PowerToWeightKwPerTonne),
            ClimbAngle = BarRange(stock, all, stats => stats.ClimbAngleDeg),
            Handling = BarRange(stock, all, scale.RawHandling),
            Offroad = BarRange(stock, all, scale.RawOffroad),
        };
    }

    public double RawHandling(PhysicalStats stats) =>
        0.5 * LateralGrip.Normalize(stats.LateralGrip) + 0.5 * StaticStabilityFactor.Normalize(stats.StaticStabilityFactor);

    public double RawOffroad(PhysicalStats stats) =>
        0.35 * GroundClearance.Normalize(stats.GroundClearanceM)
        + 0.25 * WheelDiameter.Normalize(stats.WheelDiameterM)
        + 0.25 * SuspensionTravel.Normalize(stats.SuspensionTravelM)
        + 0.15 * stats.DrivetrainFactor;

    public PerformanceBars Bars(PhysicalStats stats) => new(
        TopSpeed.Score(stats.TopSpeedKmh),
        PowerToWeight.Score(stats.PowerToWeightKwPerTonne),
        ClimbAngle.Score(stats.ClimbAngleDeg),
        Handling.Score(RawHandling(stats)),
        Offroad.Score(RawOffroad(stats)));

    /// <summary>
    /// The bar ranges as the scale's log line gives them, for example
    /// "top speed 14.85..36 km/h, power/weight 13.36..27.43 kW/t, climb 32.65..55.59 deg, handling 0.15..0.71, offroad 0.15..1".
    /// </summary>
    public string Describe() =>
        $"top speed {Text(TopSpeed)} km/h, power/weight {Text(PowerToWeight)} kW/t, climb {Text(ClimbAngle)} deg, "
        + $"handling {Text(Handling)}, offroad {Text(Offroad)}";

    private static StatRange BarRange(PhysicalStats[] stock, PhysicalStats[] all, Func<PhysicalStats, double> stat)
    {
        StatRange stockRange = StatRange.Over(stock.Select(stat));
        StatRange allRange = StatRange.Over(all.Select(stat));
        return new StatRange(BarFloorShareOfStockMin * stockRange.Min, allRange.Max);
    }

    private static string Text(StatRange range) =>
        $"{range.Min.ToString("0.##", CultureInfo.InvariantCulture)}..{range.Max.ToString("0.##", CultureInfo.InvariantCulture)}";
}
