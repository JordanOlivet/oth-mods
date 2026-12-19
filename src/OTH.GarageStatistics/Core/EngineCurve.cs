using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>What an engine tier gives the car: its full throttle curve, its rev limit and its speed limit.</summary>
internal sealed record EngineData(IReadOnlyList<TorquePoint> TorqueCurve, double MaxRpm, double? SpeedLimitKmh);

/// <summary>How the game's engine model is sampled into a torque curve (spec 6.2).</summary>
internal static class EngineCurve
{
    public const int MinPoints = 3;

    private const double MinStepRpm = 100;
    private const double StepDivisions = 4095;
    private const double KmhPerMetrePerSecond = 3.6;

    /// <summary>The rev limiter's ceiling when it cuts in below the engine's own max rpm.</summary>
    public static double EffectiveMaxRpm(double maxRpm, bool rpmLimiter, double rpmLimiterMax) =>
        rpmLimiter && rpmLimiterMax > 0 && (maxRpm <= 0 || rpmLimiterMax < maxRpm) ? rpmLimiterMax : maxRpm;

    /// <summary>The rpm at which to sample: from the idle rpm, at most 4096 steps of at least 100 rpm, then the max rpm.</summary>
    public static IEnumerable<double> SampleRpms(double idleRpm, double maxRpm)
    {
        double start = Math.Clamp(idleRpm, 0, Math.Max(0, maxRpm));
        double step = Math.Max(MinStepRpm, (maxRpm - start) / StepDivisions);
        for (double rpm = start; rpm < maxRpm; rpm += step)
        {
            yield return rpm;
        }

        yield return maxRpm;
    }

    /// <summary>The samples that make a usable curve, or an empty curve when fewer than 3 are finite or none is positive.</summary>
    public static IReadOnlyList<TorquePoint> Usable(IEnumerable<TorquePoint> samples)
    {
        TorquePoint[] finite = [.. samples.Where(point => double.IsFinite(point.Rpm) && double.IsFinite(point.TorqueNm))];
        return finite.Length < MinPoints || finite.Max(point => point.TorqueNm) <= 0 ? [] : finite;
    }

    /// <summary>The speed limiter's limit in km/h, from metres per second; null when the limiter is off.</summary>
    public static double? SpeedLimitKmh(bool speedLimiter, double speedLimitMetresPerSecond) =>
        speedLimiter ? speedLimitMetresPerSecond * KmhPerMetrePerSecond : null;
}
