using System;
using System.Linq;
using OTH.GarageStatistics.Core;
using VehiclePhysics;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// Samples an engine's full throttle curve from the game's own engine model (spec 6.2): a standalone
/// <see cref="Engine"/> on a copy of the settings, so the car's asset is never written to.
/// </summary>
internal sealed class EngineModel(WarnOnce warnings)
{
    /// <summary>
    /// The curve of an engine; <paramref name="subject"/> names it in warnings ("Car_X tier 1"). A damaged live car
    /// passes its undamaged torque cap and speed limit (m/s), so the card shows the car as it was built (spec 6.8).
    /// </summary>
    public EngineData? Read(
        string subject, Engine.Settings settings, SpeedControl.Settings? speedControl, float? torqueCapLimit = null, float? speedLimit = null)
    {
        Engine.Settings copy = Copy(settings);
        if (torqueCapLimit is { } cap)
        {
            copy.torqueCapLimit = cap;
        }

        var engine = new Engine { settings = copy };
        try
        {
            engine.Initialize();
        }
        catch (Exception exception)
        {
            // The model still answers CalculateTorque from its settings; the curve's own checks catch a bad one.
            warnings.Warn($"{subject}: the engine model did not initialize ({exception.GetType().Name}: {exception.Message}); sampled anyway");
        }

        double maxRpm = EngineCurve.EffectiveMaxRpm(copy.maxRpm, copy.rpmLimiter, copy.rpmLimiterMax);
        var curve = EngineCurve.Usable(EngineCurve.SampleRpms(copy.idleRpm, maxRpm)
            .Select(rpm => new TorquePoint(rpm, engine.CalculateTorque((float)rpm, 1f))));
        if (curve.Count == 0)
        {
            warnings.Warn($"{subject}: the engine gives no usable torque curve; the card leaves that engine out");
            return null;
        }

        double? limitKmh = speedControl is null ? null : EngineCurve.SpeedLimitKmh(speedControl.speedLimiter, speedLimit ?? speedControl.speedLimit);
        return new EngineData(curve, maxRpm, limitKmh);
    }

    private static Engine.Settings Copy(Engine.Settings source) => new()
    {
        idleRpm = source.idleRpm,
        peakRpm = source.peakRpm,
        maxRpm = source.maxRpm,
        idleRpmTorque = source.idleRpmTorque,
        peakRpmTorque = source.peakRpmTorque,
        idleRpmCurveBias = source.idleRpmCurveBias,
        peakRpmCurveBias = source.peakRpmCurveBias,
        inertia = source.inertia,
        frictionTorque = source.frictionTorque,
        rotationalFriction = source.rotationalFriction,
        viscousFriction = source.viscousFriction,
        torqueCap = source.torqueCap,
        torqueCapLimit = source.torqueCapLimit,
        powerCap = source.powerCap,
        powerCapLimit = source.powerCapLimit,
        rpmLimiter = source.rpmLimiter,
        rpmLimiterMode = source.rpmLimiterMode,
        rpmLimiterMax = source.rpmLimiterMax,
        rpmLimiterCutoffTime = source.rpmLimiterCutoffTime,
        idleControl = source.idleControl,
        maxIdleThrottle = source.maxIdleThrottle,
        activeIdleRange = source.activeIdleRange,
        activeIdleBias = source.activeIdleBias,
        canStall = source.canStall,
        stallBias = source.stallBias,
        stalledFrictionTorque = source.stalledFrictionTorque,
        starterMotorBias = source.starterMotorBias,
        maxFuelPerRev = source.maxFuelPerRev,
        fuelDensity = source.fuelDensity,
        fuelConsumptionCorrection = source.fuelConsumptionCorrection,
    };
}
