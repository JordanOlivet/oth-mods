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
    public EngineData? Read(string id, int tier, Engine.Settings settings, SpeedControl.Settings? speedControl)
    {
        Engine.Settings copy = Copy(settings);
        var engine = new Engine { settings = copy };
        try
        {
            engine.Initialize();
        }
        catch (Exception exception)
        {
            // The model still answers CalculateTorque from its settings; the curve's own checks catch a bad one.
            warnings.Warn($"{id}: the engine model of tier {tier} did not initialize ({exception.GetType().Name}: {exception.Message}); sampled anyway");
        }

        double maxRpm = EngineCurve.EffectiveMaxRpm(copy.maxRpm, copy.rpmLimiter, copy.rpmLimiterMax);
        var curve = EngineCurve.Usable(EngineCurve.SampleRpms(copy.idleRpm, maxRpm)
            .Select(rpm => new TorquePoint(rpm, engine.CalculateTorque((float)rpm, 1f))));
        if (curve.Count == 0)
        {
            warnings.Warn($"{id}: the engine of tier {tier} gives no usable torque curve; the card leaves that engine out");
            return null;
        }

        double? speedLimit = speedControl is null ? null : EngineCurve.SpeedLimitKmh(speedControl.speedLimiter, speedControl.speedLimit);
        return new EngineData(curve, maxRpm, speedLimit);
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
