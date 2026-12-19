namespace OTH.GarageStatistics.Core;

/// <summary>The kinds of upgrade effect the card can compute (spec 6.6).</summary>
internal enum EffectKind
{
    Engine,
    Wheel,
    Lift,
    Protection,
    WaterResistance,
    Winch,

    /// <summary>A cosmetic: changes nothing the card shows, and is not unknown either.</summary>
    Neutral,

    /// <summary>An effect type the card does not know: the whole part's effect is unknown.</summary>
    Unknown,
}

/// <summary>One effect of a part, read from the game into plain values.</summary>
internal readonly record struct PartEffect(EffectKind Kind, int Tier = 0, double Modifier = 0, string TypeName = "");

/// <summary>A tire's grip and the grip each tire tier adds to it (spec 6.5).</summary>
internal sealed record TireGrip(double BaseLateral, double BaseLongitudinal, double Tier1Modifier, double Tier2Modifier, double Tier3Modifier)
{
    public double Modifier(int tier) => tier switch
    {
        <= 0 => Tier1Modifier,
        1 => Tier2Modifier,
        _ => Tier3Modifier,
    };

    public double Lateral(int tier) => BaseLateral + Modifier(tier);

    public double Longitudinal(int tier) => BaseLongitudinal + Modifier(tier);
}

/// <summary>
/// What parts change on a car (spec 6.6). A value that is null leaves the car's own; the lift raise adds up.
/// </summary>
internal sealed record SpecDelta
{
    /// <summary>Raise of the body per unit of a lift part's suspension modifier, measured by OTHCarStats' author.</summary>
    public const double LiftRaisePerModifierM = 0.75;

    public EngineData? Engine { get; init; }

    public double? LateralGrip { get; init; }

    public double? LongitudinalGrip { get; init; }

    /// <summary>Added to both the CoG height and the ground clearance.</summary>
    public double LiftRaiseM { get; init; }

    public double? WinchRangeM { get; init; }

    public bool? UnderbodyProtection { get; init; }

    public bool? WaterResistance { get; init; }

    public bool IsEmpty => this == new SpecDelta();

    /// <summary>The raise a lift part gives over the lift already mounted.</summary>
    public static double LiftRaise(double modifier, double mountedModifier) => LiftRaisePerModifierM * (modifier - mountedModifier);

    /// <summary>Both deltas, the later one's values replacing the earlier one's, the lift raises added.</summary>
    public static SpecDelta Merge(SpecDelta earlier, SpecDelta later) => new()
    {
        Engine = later.Engine ?? earlier.Engine,
        LateralGrip = later.LateralGrip ?? earlier.LateralGrip,
        LongitudinalGrip = later.LongitudinalGrip ?? earlier.LongitudinalGrip,
        LiftRaiseM = earlier.LiftRaiseM + later.LiftRaiseM,
        WinchRangeM = later.WinchRangeM ?? earlier.WinchRangeM,
        UnderbodyProtection = later.UnderbodyProtection ?? earlier.UnderbodyProtection,
        WaterResistance = later.WaterResistance ?? earlier.WaterResistance,
    };

    public CarSpec ApplyTo(CarSpec spec) => spec with
    {
        TorqueCurve = Engine?.TorqueCurve ?? spec.TorqueCurve,
        MaxRpm = Engine?.MaxRpm ?? spec.MaxRpm,
        SpeedLimitKmh = Engine is { } engine ? engine.SpeedLimitKmh : spec.SpeedLimitKmh,
        TireLateralGrip = LateralGrip ?? spec.TireLateralGrip,
        TireLongitudinalGrip = LongitudinalGrip ?? spec.TireLongitudinalGrip,
        CogHeightM = spec.CogHeightM + LiftRaiseM,
        GroundClearanceM = spec.GroundClearanceM + LiftRaiseM,
        WinchRangeM = WinchRangeM ?? spec.WinchRangeM,
        HasUnderbodyProtection = UnderbodyProtection ?? spec.HasUnderbodyProtection,
        HasWaterResistance = WaterResistance ?? spec.HasWaterResistance,
    };
}
