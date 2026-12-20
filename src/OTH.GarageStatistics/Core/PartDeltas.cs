using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>A part as the card reads it: the item id that tells parts apart, and its effects in order.</summary>
internal sealed record CarPart(string ItemId, IReadOnlyList<PartEffect> Effects);

/// <summary>What a part's effect is computed from on a given car: its engine tiers, its tires and its prefab's winch.</summary>
/// <param name="EngineTiers">The car's engine tiers; null for a tier whose curve is empty.</param>
/// <param name="PrefabWinchRangeM">The winch range of the car's prefab, the base a winch modifier multiplies.</param>
internal sealed record PartContext(IReadOnlyList<EngineData?> EngineTiers, TireGrip Tires, double? PrefabWinchRangeM);

/// <summary>What a highlighted part would change on the car, if anything (spec 4.3 step 7, 6.6).</summary>
internal abstract record PartPreview
{
    /// <summary>No preview: no part, a part already mounted, or a part that changes nothing the card shows.</summary>
    public sealed record None : PartPreview;

    /// <summary>The part's effect cannot be computed: the card says "effect unknown".</summary>
    public sealed record Unknown : PartPreview;

    public sealed record Change(SpecDelta Delta) : PartPreview;
}

/// <summary>The deltas of parts on a car (spec 6.6): one part, the owned configuration, a preview.</summary>
internal static class PartDeltas
{
    /// <summary>
    /// The merged delta of a part's effects, or null when it is unknown: an effect type the card does not know, an
    /// engine tier the car lacks, a winch the prefab lacks, or a lift while the mounted lift cannot be read.
    /// </summary>
    /// <param name="current">The car the part goes on: its speed limiter decides whether an engine tier is known.</param>
    /// <param name="mountedLiftModifier">The lift already mounted, which a lift part's raise counts from; null when unreadable.</param>
    public static SpecDelta? Of(CarPart part, PartContext context, CarSpec current, double? mountedLiftModifier)
    {
        var delta = new SpecDelta();
        foreach (PartEffect effect in part.Effects)
        {
            SpecDelta? next = effect.Kind switch
            {
                EffectKind.Engine => Engine(effect.Tier, context, current),
                EffectKind.Wheel => Wheel(effect.Tier, context),
                EffectKind.Lift => mountedLiftModifier is { } mounted
                    ? new SpecDelta { LiftRaiseM = SpecDelta.LiftRaise(effect.Modifier, mounted) }
                    : null,
                EffectKind.Protection => new SpecDelta { UnderbodyProtection = true },
                EffectKind.WaterResistance => new SpecDelta { WaterResistance = true },
                EffectKind.Winch => Winch(effect.Modifier, context),
                EffectKind.Neutral => new SpecDelta(),
                _ => null,
            };
            if (next is null)
            {
                return null;
            }

            delta = SpecDelta.Merge(delta, next);
        }

        return delta;
    }

    /// <summary>
    /// The owned configuration (spec 6.6): the merged deltas of every mounted part on the stock car, each lift counted
    /// from no lift so several lifts add up; null when one part is unknown.
    /// </summary>
    public static SpecDelta? Owned(CarSpec stock, IEnumerable<CarPart> mounted, PartContext context)
    {
        var delta = new SpecDelta();
        foreach (CarPart part in mounted)
        {
            if (Of(part, context, stock, 0) is not { } partDelta)
            {
                return null;
            }

            delta = SpecDelta.Merge(delta, partDelta);
        }

        return delta;
    }

    /// <summary>The largest lift modifier among the mounted parts, 0 when none lifts the car.</summary>
    public static double MountedLift(IEnumerable<CarPart> mounted) =>
        mounted.SelectMany(part => part.Effects).Where(effect => effect.Kind == EffectKind.Lift)
            .Select(effect => effect.Modifier).DefaultIfEmpty(0).Max();

    /// <summary>
    /// The preview of a highlighted part on the shown car. <paramref name="mounted"/> is null when the mounted parts
    /// cannot be read: the part then counts as not mounted, and a lift's effect is unknown.
    /// </summary>
    public static PartPreview Preview(CarPart? highlighted, IReadOnlyCollection<CarPart>? mounted, CarSpec shown, PartContext context)
    {
        if (highlighted is null
            || mounted?.Any(part => string.Equals(part.ItemId, highlighted.ItemId, StringComparison.Ordinal)) == true)
        {
            return new PartPreview.None();
        }

        SpecDelta? delta = Of(highlighted, context, shown, mounted is null ? null : MountedLift(mounted));
        return delta switch
        {
            null => new PartPreview.Unknown(),
            { IsEmpty: true } => new PartPreview.None(),
            _ => new PartPreview.Change(delta),
        };
    }

    /// <summary>Engine tier <paramref name="tier"/>, or null when the car lacks it or it would drop the car's speed limiter.</summary>
    public static SpecDelta? Engine(int tier, PartContext context, CarSpec current)
    {
        if (tier < 0 || tier >= context.EngineTiers.Count || context.EngineTiers[tier] is not { } engine
            || (engine.SpeedLimitKmh is null && current.SpeedLimitKmh is not null))
        {
            return null;
        }

        return new SpecDelta { Engine = engine };
    }

    public static SpecDelta Wheel(int tier, PartContext context) =>
        new() { LateralGrip = context.Tires.Lateral(tier), LongitudinalGrip = context.Tires.Longitudinal(tier) };

    /// <summary>The prefab's winch range times the modifier, or null when that is no finite positive range.</summary>
    public static SpecDelta? Winch(double modifier, PartContext context)
    {
        double range = (context.PrefabWinchRangeM ?? double.NaN) * modifier;
        return double.IsFinite(range) && range > 0 ? new SpecDelta { WinchRangeM = range } : null;
    }
}
