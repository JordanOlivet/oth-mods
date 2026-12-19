using System;
using System.Collections.Generic;

namespace OTH.GarageStatistics.Core;

/// <summary>The theoretical top speed in one gear of one range, labelled "2H" for the second gear in high range.</summary>
internal readonly record struct GearSpeed(string Label, double Kmh);

/// <summary>What a spec means on the road (spec 6.9), before any scale.</summary>
internal sealed record PhysicalStats
{
    public double PeakPowerKw { get; init; }

    public double PeakPowerRpm { get; init; }

    public double PeakTorqueNm { get; init; }

    public double PeakTorqueRpm { get; init; }

    public double PowerToWeightKwPerTonne { get; init; }

    /// <summary>Low range gears first, when the car has one, then high range.</summary>
    public IReadOnlyList<GearSpeed> GearSpeeds { get; init; } = [];

    public double TopSpeedKmh { get; init; }

    public double ClimbAngleDeg { get; init; }

    public double StaticStabilityFactor { get; init; }

    /// <summary>The front axle's share of the weight in percent; NaN when it cannot be told.</summary>
    public double FrontWeightPercent { get; init; }

    public double TipSideDeg { get; init; }

    public double TipUphillDeg { get; init; }

    public double TipDownhillDeg { get; init; }

    public double TurningRadiusM { get; init; }

    public double WheelDiameterM { get; init; }

    public double LateralGrip { get; init; }

    public double GroundClearanceM { get; init; }

    public double SuspensionTravelM { get; init; }

    /// <summary>0 for a 4x2, up to 1 for a 4x4 with a low range and a locked differential.</summary>
    public double DrivetrainFactor { get; init; }
}

/// <summary>Computes <see cref="PhysicalStats"/> from a sanitized <see cref="CarSpec"/> (spec 6.9).</summary>
internal static class PhysicalStatsCalculator
{
    public const double Gravity = 9.81;

    private const double RpmStep = 10;
    private const int MaxSamples = 20_001;
    private const double KmhPerMetrePerSecond = 3.6;

    public static PhysicalStats Compute(CarSpec spec)
    {
        (double powerKw, double powerRpm, double torqueNm, double torqueRpm) = Peaks(spec.TorqueCurve, spec.MaxRpm);
        List<GearSpeed> gearSpeeds = GearSpeeds(spec);
        double height = spec.CogHeightM;
        double wheelbase = spec.WheelbaseM;
        double toRear = spec.CogToRearAxleM;
        return new PhysicalStats
        {
            PeakPowerKw = powerKw,
            PeakPowerRpm = powerRpm,
            PeakTorqueNm = torqueNm,
            PeakTorqueRpm = torqueRpm,
            PowerToWeightKwPerTonne = powerKw / (spec.MassKg / 1000),
            GearSpeeds = gearSpeeds,
            TopSpeedKmh = TopSpeed(gearSpeeds),
            ClimbAngleDeg = ClimbAngle(spec, torqueNm),
            StaticStabilityFactor = spec.TrackWidthM / (2 * height),
            FrontWeightPercent = Math.Clamp(toRear / wheelbase * 100, 0, 100),
            TipSideDeg = TipAngle(spec.TrackWidthM / 2, height),
            TipUphillDeg = TipAngle(toRear, height),
            TipDownhillDeg = TipAngle(wheelbase - toRear, height),
            TurningRadiusM = wheelbase / Math.Tan(Radians(spec.MaxSteerAngleDeg)) + spec.TrackWidthM / 2,
            WheelDiameterM = 2 * spec.WheelRadiusM,
            LateralGrip = spec.TireLateralGrip,
            GroundClearanceM = spec.GroundClearanceM,
            SuspensionTravelM = spec.SuspensionTravelM,
            DrivetrainFactor = DrivetrainFactor(spec),
        };
    }

    /// <summary>Linear between the curve's points, its end values held outside them; 0 for an empty curve.</summary>
    public static double TorqueAt(IReadOnlyList<TorquePoint> curve, double rpm)
    {
        if (curve.Count == 0)
        {
            return 0;
        }

        if (rpm <= curve[0].Rpm)
        {
            return curve[0].TorqueNm;
        }

        for (int index = 1; index < curve.Count; index++)
        {
            TorquePoint high = curve[index];
            if (rpm <= high.Rpm)
            {
                TorquePoint low = curve[index - 1];
                double span = high.Rpm - low.Rpm;
                return span <= 0 ? high.TorqueNm : low.TorqueNm + (high.TorqueNm - low.TorqueNm) * (rpm - low.Rpm) / span;
            }
        }

        return curve[^1].TorqueNm;
    }

    public static double PowerKw(double torqueNm, double rpm) => torqueNm * rpm * Math.PI / 30 / 1000;

    private static (double PowerKw, double PowerRpm, double TorqueNm, double TorqueRpm) Peaks(
        IReadOnlyList<TorquePoint> curve, double maxRpm)
    {
        if (curve.Count == 0)
        {
            return (0, 0, 0, 0);
        }

        double bestPower = double.NegativeInfinity, bestPowerRpm = 0, bestTorque = double.NegativeInfinity, bestTorqueRpm = 0;
        double start = curve[0].Rpm;
        for (int sample = 0; sample < MaxSamples; sample++)
        {
            double rpm = start + sample * RpmStep;
            if (rpm > maxRpm)
            {
                break;
            }

            double torque = TorqueAt(curve, rpm);
            double power = PowerKw(torque, rpm);
            // Strictly greater keeps the first sample of a plateau, as the card reports it.
            if (power > bestPower)
            {
                bestPower = power;
                bestPowerRpm = rpm;
            }

            if (torque > bestTorque)
            {
                bestTorque = torque;
                bestTorqueRpm = rpm;
            }
        }

        return double.IsNegativeInfinity(bestPower) ? (0, 0, 0, 0) : (bestPower, bestPowerRpm, bestTorque, bestTorqueRpm);
    }

    private static List<GearSpeed> GearSpeeds(CarSpec spec)
    {
        var speeds = new List<GearSpeed>();
        if (spec.LowRangeRatio is { } low)
        {
            AddRange(speeds, spec, low, "L");
        }

        AddRange(speeds, spec, spec.HighRangeRatio, "H");
        return speeds;
    }

    private static void AddRange(List<GearSpeed> speeds, CarSpec spec, double rangeRatio, string range)
    {
        double wheelRadPerSecondPerRatio = spec.MaxRpm * Math.PI / 30;
        for (int gear = 0; gear < spec.ForwardGearRatios.Count; gear++)
        {
            double ratio = spec.ForwardGearRatios[gear] * spec.FinalDrive * rangeRatio;
            double kmh = wheelRadPerSecondPerRatio * spec.WheelRadiusM / ratio * KmhPerMetrePerSecond;
            if (spec.SpeedLimitKmh is { } limit)
            {
                kmh = Math.Min(kmh, limit);
            }

            speeds.Add(new GearSpeed($"{gear + 1}{range}", kmh));
        }
    }

    private static double TopSpeed(List<GearSpeed> speeds)
    {
        double top = 0;
        foreach (GearSpeed speed in speeds)
        {
            if (speed.Label.EndsWith('H') && speed.Kmh > top)
            {
                top = speed.Kmh;
            }
        }

        return top;
    }

    private static double ClimbAngle(CarSpec spec, double peakTorqueNm)
    {
        if (spec.ForwardGearRatios.Count == 0)
        {
            return 0;
        }

        double range = spec.LowRangeRatio ?? spec.HighRangeRatio;
        double wheelForce = peakTorqueNm * spec.ForwardGearRatios[0] * spec.FinalDrive * range * spec.DrivelineEfficiency
            / spec.WheelRadiusM;
        double byTorque = Math.Asin(Math.Min(1, wheelForce / (spec.MassKg * Gravity)));
        double byGrip = Math.Atan(spec.TireLongitudinalGrip);
        return Degrees(Math.Min(byTorque, byGrip));
    }

    private static double TipAngle(double lever, double height) => Math.Max(0, Degrees(Math.Atan(lever / height)));

    private static double DrivetrainFactor(CarSpec spec)
    {
        if (spec.Drive == DriveKind.TwoWheel)
        {
            return 0;
        }

        double factor = spec.LowRangeRatio is null ? 0.5 : 0.8;
        if (spec.CenterDifferential == DifferentialKind.Locked || spec.InterAxleDifferential == DifferentialKind.Locked)
        {
            factor += 0.2;
        }

        return Math.Min(1, factor);
    }

    private static double Radians(double degrees) => degrees * Math.PI / 180;

    private static double Degrees(double radians) => radians * 180 / Math.PI;
}
