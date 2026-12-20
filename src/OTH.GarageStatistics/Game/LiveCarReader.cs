using System;
using System.Collections.Generic;
using System.Linq;
using OTH.GarageStatistics.Core;
using UnityEngine;
using VehiclePhysics;

namespace OTH.GarageStatistics.Game;

/// <summary>The live car read: its spec, and the torque its damage takes away when it shows.</summary>
internal sealed record LiveSpec(CarSpec Spec, int? DamagePercent);

/// <summary>
/// Reads the live car's spec from the car itself (spec 6.2 to 6.5, 6.7 step 1) and its damage (6.8). The parts it
/// carries count through what they changed on the car; the inventory's mounted parts come with the previews.
/// </summary>
internal sealed class LiveCarReader(EngineModel engines, WarnOnce warnings)
{
    public LiveSpec Read(LiveCar live, CatalogCar car, StockCar stock)
    {
        VPVehicleController vehicle = live.Vehicle;
        Transform root = vehicle.transform;
        var axles = vehicle.axles;
        if (axles is null || axles.Length < 2 || axles.Take(2).Any(axle => axle?.leftWheel is null || axle.rightWheel is null))
        {
            throw new InvalidOperationException("the live car has fewer than two axles with both wheels");
        }

        (double? torqueMultiplier, CarDamageSystem? damage) = Damage(car.Id, vehicle);
        bool undamagedCaps = torqueMultiplier is < CarDamage.UndamagedCapsBelow && damage != null
            && damage.originalMaxTorque > 0 && damage.originalSpeedLimit > 0;
        EngineData? engine = vehicle.engine is null ? null : engines.Read(
            $"{car.Id} live", vehicle.engine, vehicle.speedControl,
            undamagedCaps ? damage!.originalMaxTorque : null, undamagedCaps ? damage!.originalSpeedLimit : null);

        WheelColliderBehaviour frontLeft = axles[0].leftWheel;
        VPFunselektor3DWheelCollider? frontLeftCollider = frontLeft.TryCast<VPFunselektor3DWheelCollider>();
        double radius = frontLeftCollider?.radius ?? frontLeft.tireRadius;
        AxleLayout layout = CarLayout.Axles(
            Local(root, axles[0].leftWheel.transform.position), Local(root, axles[0].rightWheel.transform.position),
            Local(root, axles[1].leftWheel.transform.position), Local(root, axles[1].rightWheel.transform.position));
        double ground = ContactGroundY(vehicle) ?? layout.GroundY(radius);
        Rigidbody? body = vehicle.cachedRigidbody ?? vehicle.GetComponent<Rigidbody>();
        if (body == null)
        {
            throw new InvalidOperationException("the live car has no rigidbody");
        }

        LocalPoint centerOfMass = Local(root, body.worldCenterOfMass);
        double? bottom = PrefabReader.BodyBottom(vehicle.gameObject, root)
            ?? CarLayout.BottomFromBounds(car.Info.carColliderBoundsCenter.y, car.Info.carColliderBounds.y);
        List<PartEffect> mounted = MountedEffects(vehicle);
        int tireTier = mounted.Where(effect => effect.Kind == EffectKind.Wheel).Select(effect => effect.Tier).DefaultIfEmpty(0).Max();
        TireGrip tires = Tires(vehicle.tireData) ?? stock.Tires;
        double highRange = CarLayout.HighRange(vehicle.highLowGearsDifferential?.highGearsGearRatio ?? 0, vehicle.differential?.gearRatio ?? 1);
        DifferentialKind center = StockCarReader.Kind(vehicle.centerDifferential);
        Driveline.Settings? driveline = vehicle.driveline;
        bool severalAxles = driveline is not null && driveline.drivenAxles is not (Driveline.DrivenAxles.None or Driveline.DrivenAxles.SingleAxle);

        var spec = stock.Spec with
        {
            MassKg = body.mass,
            TorqueCurve = engine?.TorqueCurve ?? [],
            MaxRpm = engine?.MaxRpm ?? 0,
            SpeedLimitKmh = engine?.SpeedLimitKmh,
            ForwardGearRatios = vehicle.gearbox?.forwardGearRatios is { } ratios ? [.. ratios.Select(ratio => (double)ratio)] : [],
            HighRangeRatio = highRange,
            LowRangeRatio = CarLayout.LowRange(vehicle.highLowGearsDifferential?.lowGearsGearRatio ?? 0, highRange),
            DrivelineEfficiency = driveline?.efficiency ?? 0,
            Drive = CarLayout.Drive(severalAxles, center),
            CenterDifferential = center,
            InterAxleDifferential = StockCarReader.Kind(vehicle.interAxleDifferential),
            WheelRadiusM = radius,
            TireWidthM = frontLeftCollider?.tireWidth,
            TireLateralGrip = tires.Lateral(tireTier),
            TireLongitudinalGrip = tires.Longitudinal(tireTier),
            WheelbaseM = layout.WheelbaseM,
            TrackWidthM = layout.TrackWidthM,
            CogHeightM = centerOfMass.Y - ground,
            CogToRearAxleM = centerOfMass.Z - layout.RearAxleZ,
            GroundClearanceM = bottom is { } bodyBottom ? bodyBottom - ground : 0,
            SuspensionTravelM = frontLeftCollider?.suspensionTravel ?? stock.Spec.SuspensionTravelM,
            MaxSteerAngleDeg = vehicle.steering?.maxSteerAngle ?? 0,
            WinchRangeM = vehicle.GetComponentInChildren<VehicleWinchSystem>(true)?.MaxWinchRange,
            HasUnderbodyProtection = mounted.Any(effect => effect.Kind == EffectKind.Protection),
            HasWaterResistance = mounted.Any(effect => effect.Kind == EffectKind.WaterResistance),
        };
        return new LiveSpec(spec, torqueMultiplier is { } multiplier ? CarDamage.LostTorquePercent(multiplier) : null);
    }

    private (double? TorqueMultiplier, CarDamageSystem? System) Damage(string id, VPVehicleController vehicle)
    {
        CarDamageSystem? damage = vehicle.GetComponent<CarDamageSystem>() ?? vehicle.GetComponentInChildren<CarDamageSystem>(true);
        AnimationCurve? curve = damage == null || damage.damageEffects == null ? null : damage.damageEffects.torqueMultiplier;
        if (damage == null || curve == null || !(damage.MaxDamageAmount > 0))
        {
            warnings.Warn($"{id}: the live car's damage cannot be read (no damage system, curve or maximum); the damage line stays off");
            return (null, damage);
        }

        double multiplier = curve.Evaluate((float)CarDamage.Share(damage.DamageAmount, damage.MaxDamageAmount));
        return (double.IsFinite(multiplier) ? multiplier : null, damage);
    }

    private static List<PartEffect> MountedEffects(VPVehicleController vehicle)
    {
        var effects = new List<PartEffect>();
        VehicleCustomizationController? customization = LiveCarFinder.Customization(vehicle);
        var upgrades = customization == null ? null : customization.GetMountedUpgrades();
        if (upgrades is null)
        {
            return effects;
        }

        foreach (VehicleUpgrade upgrade in upgrades)
        {
            if (upgrade?.Effects is not { } partEffects)
            {
                continue;
            }

            foreach (UpgradeEffect effect in partEffects)
            {
                if (effect is not null)
                {
                    effects.Add(EffectReader.Read(effect));
                }
            }
        }

        return effects;
    }

    private static TireGrip? Tires(TireDataStandardAsset? asset) => asset == null ? null : new TireGrip(
        asset.tireSettings.lateralPeakFriction, asset.tireSettings.longitudinalPeakFriction,
        asset.tier1GripModifier, asset.tier2GripModifier, asset.tier3GripModifier);

    /// <summary>The ground's height in the car's frame from its wheels' contacts (spec 6.4), null when they give none.</summary>
    public static double? ContactGroundY(VPVehicleController vehicle) => CarLayout.ContactGroundY(Contacts(vehicle, vehicle.transform));

    private static IEnumerable<(bool Grounded, LocalPoint Point)> Contacts(VPVehicleController vehicle, Transform root)
    {
        var states = vehicle.wheelState;
        if (states is null)
        {
            yield break;
        }

        foreach (var state in states)
        {
            if (state is null)
            {
                continue;
            }

            var point = state.wheelContact.point;
            yield return (state.grounded, Local(root, new Vector3(point.x, point.y, point.z)));
        }
    }

    private static LocalPoint Local(Transform root, Vector3 world)
    {
        Vector3 local = root.InverseTransformPoint(world);
        return new LocalPoint(local.x, local.y, local.z);
    }
}
