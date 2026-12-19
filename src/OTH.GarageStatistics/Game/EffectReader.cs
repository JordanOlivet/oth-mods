using OTH.GarageStatistics.Core;

namespace OTH.GarageStatistics.Game;

/// <summary>Classifies a part's effect by its runtime type (spec 6.6).</summary>
internal static class EffectReader
{
    public static PartEffect Read(UpgradeEffect effect)
    {
        if (effect.TryCast<EngineUpgradeEffect>() is { } engine)
        {
            return new PartEffect(EffectKind.Engine, Tier: engine.tier);
        }

        if (effect.TryCast<WheelUpgradeEffect>() is { } wheel)
        {
            return new PartEffect(EffectKind.Wheel, Tier: wheel.tier);
        }

        if (effect.TryCast<SuspensionLiftUpgradeEffect>() is { } lift)
        {
            return new PartEffect(EffectKind.Lift, Modifier: lift.suspensionModifier);
        }

        if (effect.TryCast<WinchUpgradeEffect>() is { } winch)
        {
            return new PartEffect(EffectKind.Winch, Modifier: winch.MaxRangeModifier);
        }

        if (effect.TryCast<ProtectionUpgradeEffect>() is not null)
        {
            return new PartEffect(EffectKind.Protection);
        }

        if (effect.TryCast<WaterResistanceUpgradeEffect>() is not null)
        {
            return new PartEffect(EffectKind.WaterResistance);
        }

        if (effect.TryCast<LiveryAppliedEffect>() is not null
            || effect.TryCast<HeadlightsMountedEffect>() is not null
            || effect.TryCast<LightCoversAppliedEffect>() is not null)
        {
            return new PartEffect(EffectKind.Neutral);
        }

        return new PartEffect(EffectKind.Unknown, TypeName: effect.GetIl2CppType().Name);
    }
}
