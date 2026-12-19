using System.Collections.Generic;

namespace OTH.GarageStatistics.Core;

/// <summary>How many axles the engine drives, and whether a center differential lets them turn apart.</summary>
internal enum DriveKind
{
    TwoWheel,
    FourWheelPartTime,
    FourWheelFullTime,
}

/// <summary>A differential as the card names it; <see cref="None"/> when the car has none.</summary>
internal enum DifferentialKind
{
    None,
    Open,
    Locked,
    LimitedSlip,
}

/// <summary>One point of a full throttle torque curve.</summary>
internal readonly record struct TorquePoint(double Rpm, double TorqueNm);

/// <summary>
/// A car as the card sees it, in SI units and the car's local frame, with no game type: the readers fill it from a
/// stock prefab or the live car, and the part deltas derive new ones from it. A field the reader could not get is
/// null when it is optional, and NaN otherwise until <see cref="SpecSanitizer"/> fixes it.
/// </summary>
internal sealed record CarSpec
{
    /// <summary>The <c>CarInfo</c> asset name, which matches cars everywhere, case-insensitive.</summary>
    public string Id { get; init; } = "";

    public string Name { get; init; } = "";

    public double MassKg { get; init; }

    /// <summary>Full throttle torque by rpm, sorted by rpm once sanitized.</summary>
    public IReadOnlyList<TorquePoint> TorqueCurve { get; init; } = [];

    public double MaxRpm { get; init; }

    /// <summary>The speed limiter's limit; null when the car has none.</summary>
    public double? SpeedLimitKmh { get; init; }

    public IReadOnlyList<double> ForwardGearRatios { get; init; } = [];

    /// <summary>Always 1 from the readers: the range ratios carry the axle ratio.</summary>
    public double FinalDrive { get; init; } = 1;

    public double HighRangeRatio { get; init; } = 1;

    /// <summary>Null when the car has no low range.</summary>
    public double? LowRangeRatio { get; init; }

    public double DrivelineEfficiency { get; init; }

    public DriveKind Drive { get; init; }

    public DifferentialKind CenterDifferential { get; init; }

    public DifferentialKind InterAxleDifferential { get; init; }

    public double WheelRadiusM { get; init; }

    public double? TireWidthM { get; init; }

    public double TireLateralGrip { get; init; }

    public double TireLongitudinalGrip { get; init; }

    public double WheelbaseM { get; init; }

    public double TrackWidthM { get; init; }

    public double CogHeightM { get; init; }

    /// <summary>The center of gravity's distance ahead of the rear axle.</summary>
    public double CogToRearAxleM { get; init; }

    public double GroundClearanceM { get; init; }

    public double SuspensionTravelM { get; init; }

    public double MaxSteerAngleDeg { get; init; }

    public double WinchMaxTensionN { get; init; }

    public double? WinchRangeM { get; init; }

    public bool HasUnderbodyProtection { get; init; }

    public bool HasWaterResistance { get; init; }
}
