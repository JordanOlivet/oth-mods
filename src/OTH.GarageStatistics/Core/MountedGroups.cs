using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// The best part of each group in a list of mounted parts (spec 6.7 step 3): engine tier, wheel tier, lift, winch,
/// each null when no part of the list has it, and protection and water resistance.
/// </summary>
internal sealed record MountedGroups(int? EngineTier, int? WheelTier, double? LiftModifier, double? WinchModifier, bool Protection, bool WaterResistance)
{
    private const double LiftTolerance = 0.0001;

    public static MountedGroups Of(IEnumerable<CarPart> parts)
    {
        PartEffect[] effects = [.. parts.SelectMany(part => part.Effects)];
        return new MountedGroups(
            (int?)Best(effects, EffectKind.Engine, effect => effect.Tier),
            (int?)Best(effects, EffectKind.Wheel, effect => effect.Tier),
            Best(effects, EffectKind.Lift, effect => effect.Modifier),
            Best(effects, EffectKind.Winch, effect => effect.Modifier),
            effects.Any(effect => effect.Kind == EffectKind.Protection),
            effects.Any(effect => effect.Kind == EffectKind.WaterResistance));
    }

    /// <summary>
    /// What the inventory's parts change on the live car as it was read, which still carries <paramref name="carried"/>:
    /// the card follows a part right after it is mounted, before the car is rebuilt (F14). Null when it is unknown: a
    /// group the car carries is missing from the inventory's list, or a differing group cannot be computed.
    /// </summary>
    public static SpecDelta? CarriedToInventory(MountedGroups carried, MountedGroups inventory, PartContext context, CarSpec live)
    {
        if ((carried.EngineTier is not null && inventory.EngineTier is null)
            || (carried.WheelTier is not null && inventory.WheelTier is null)
            || (carried.LiftModifier is not null && inventory.LiftModifier is null)
            || (carried.WinchModifier is not null && inventory.WinchModifier is null)
            || (carried.Protection && !inventory.Protection)
            || (carried.WaterResistance && !inventory.WaterResistance))
        {
            return null;
        }

        var delta = new SpecDelta();
        if (inventory.EngineTier is { } engineTier && engineTier != carried.EngineTier)
        {
            if (PartDeltas.Engine(engineTier, context, live) is not { } engine)
            {
                return null;
            }

            delta = SpecDelta.Merge(delta, engine);
        }

        if (inventory.WheelTier is { } wheelTier && wheelTier != carried.WheelTier)
        {
            delta = SpecDelta.Merge(delta, PartDeltas.Wheel(wheelTier, context));
        }

        double carriedLift = carried.LiftModifier ?? 0;
        if (inventory.LiftModifier is { } lift && Math.Abs(lift - carriedLift) > LiftTolerance)
        {
            delta = SpecDelta.Merge(delta, new SpecDelta { LiftRaiseM = SpecDelta.LiftRaise(lift, carriedLift) });
        }

        if (inventory.Protection && !carried.Protection)
        {
            delta = delta with { UnderbodyProtection = true };
        }

        if (inventory.WaterResistance && !carried.WaterResistance)
        {
            delta = delta with { WaterResistance = true };
        }

        if (inventory.WinchModifier is { } winch && winch != carried.WinchModifier)
        {
            if (PartDeltas.Winch(winch, context) is not { } winchDelta)
            {
                return null;
            }

            delta = SpecDelta.Merge(delta, winchDelta);
        }

        return delta;
    }

    private static double? Best(IEnumerable<PartEffect> effects, EffectKind kind, Func<PartEffect, double> value)
    {
        double[] values = [.. effects.Where(effect => effect.Kind == kind).Select(value)];
        return values.Length == 0 ? null : values.Max();
    }
}
