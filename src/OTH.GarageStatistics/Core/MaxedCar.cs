using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// A car with the best of every part it can buy (spec 6.6), the top end of the scale: the highest engine tier, wheel
/// tier, lift and winch, with protection and water resistance when a part gives them. An effect that cannot be
/// computed is left out, and described for a warning.
/// </summary>
internal static class MaxedCar
{
    /// <param name="stock">The stock tier 0 car.</param>
    /// <param name="effects">The effects of every part the car can buy.</param>
    /// <param name="engineTiers">The car's engine tiers; null for a tier whose curve is empty.</param>
    /// <param name="prefabWinchRangeM">The winch range of the car's prefab, the base a winch modifier multiplies.</param>
    public static SpecDelta Delta(
        CarSpec stock, IReadOnlyCollection<PartEffect> effects, IReadOnlyList<EngineData?> engineTiers,
        TireGrip tires, double? prefabWinchRangeM, ICollection<string> warnings)
    {
        var delta = new SpecDelta();
        foreach (string typeName in effects.Where(effect => effect.Kind == EffectKind.Unknown).Select(effect => effect.TypeName).Distinct())
        {
            warnings.Add($"{stock.Id}: maxed car: effect type {typeName} is unknown, left out");
        }

        if (Best(effects, EffectKind.Engine, effect => effect.Tier) is { } engineTier)
        {
            delta = delta with { Engine = Engine(stock.Id, (int)engineTier, engineTiers, warnings) };
        }

        if (Best(effects, EffectKind.Wheel, effect => effect.Tier) is { } wheelTier)
        {
            delta = delta with { LateralGrip = tires.Lateral((int)wheelTier), LongitudinalGrip = tires.Longitudinal((int)wheelTier) };
        }

        if (Best(effects, EffectKind.Lift, effect => effect.Modifier) is { } lift)
        {
            delta = delta with { LiftRaiseM = SpecDelta.LiftRaise(lift, 0) };
        }

        if (Best(effects, EffectKind.Winch, effect => effect.Modifier) is { } winch)
        {
            delta = delta with { WinchRangeM = WinchRange(stock.Id, winch, prefabWinchRangeM, warnings) };
        }

        if (effects.Any(effect => effect.Kind == EffectKind.Protection))
        {
            delta = delta with { UnderbodyProtection = true };
        }

        if (effects.Any(effect => effect.Kind == EffectKind.WaterResistance))
        {
            delta = delta with { WaterResistance = true };
        }

        return delta;
    }

    private static double? Best(IEnumerable<PartEffect> effects, EffectKind kind, Func<PartEffect, double> value)
    {
        double[] values = [.. effects.Where(effect => effect.Kind == kind).Select(value)];
        return values.Length == 0 ? null : values.Max();
    }

    private static EngineData? Engine(string id, int tier, IReadOnlyList<EngineData?> engineTiers, ICollection<string> warnings)
    {
        if (engineTiers.Count == 0)
        {
            warnings.Add($"{id}: maxed car: engine tier {Text(tier)} wanted, the car has no tier; engine left out");
            return null;
        }

        int last = engineTiers.Count - 1;
        if (tier > last)
        {
            warnings.Add($"{id}: maxed car: engine tier {Text(tier)} wanted, the car's last is {Text(last)}; tier {Text(last)} used");
            tier = last;
        }

        EngineData? engine = engineTiers[Math.Max(0, tier)];
        if (engine is null)
        {
            warnings.Add($"{id}: maxed car: engine tier {Text(tier)} has no torque curve; engine left out");
        }

        return engine;
    }

    private static double? WinchRange(string id, double modifier, double? prefabWinchRangeM, ICollection<string> warnings)
    {
        double range = (prefabWinchRangeM ?? double.NaN) * modifier;
        if (double.IsFinite(range) && range > 0)
        {
            return range;
        }

        warnings.Add($"{id}: maxed car: winch modifier {modifier.ToString(CultureInfo.InvariantCulture)} on a prefab range of "
            + $"{prefabWinchRangeM?.ToString(CultureInfo.InvariantCulture) ?? "none"}; winch range left out");
        return null;
    }

    private static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);
}
