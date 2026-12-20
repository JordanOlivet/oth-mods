using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using OTH.GarageStatistics.Core;
using VehiclePhysics;

namespace OTH.GarageStatistics.Game;

/// <summary>A catalog car in stock form, with what its parts need to build on it.</summary>
internal sealed record StockCar(CarSpec Spec, IReadOnlyList<EngineData?> EngineTiers, TireGrip Tires, double? PrefabWinchRangeM, IReadOnlyList<PartEffect> PartEffects)
{
    /// <summary>What a part's effect is computed from on this car.</summary>
    public PartContext Parts => new(EngineTiers, Tires, PrefabWinchRangeM);
}

/// <summary>Reads a catalog car's stock tier 0 spec from its <c>CarInfo</c> and its prefab (spec 6.2 to 6.5).</summary>
internal sealed class StockCarReader(EngineModel engines, WarnOnce warnings)
{
    private const double MassToleranceKg = 0.5;
    private const double RadiusToleranceM = 0.001;

    private readonly Dictionary<string, EngineData?> engineCache = [];

    public StockCar Read(CatalogCar car)
    {
        CarInfo info = car.Info;
        VehicleControllerSetup setup = info.carCategorySetup;
        PrefabData prefab = PrefabReader.Read(car.Id);
        List<EngineData?> tiers = EngineTiers(car.Id, setup);
        EngineData? engine = tiers.Count > 0 ? tiers[0] : null;

        double radius = info.suspensionSetup.radius;
        if (prefab.WheelColliderRadiusM is { } colliderRadius && Math.Abs(colliderRadius - radius) > RadiusToleranceM)
        {
            warnings.Warn($"{car.Id}: the prefab's wheel radius {Text(colliderRadius)} m differs from the catalog's {Text(radius)} m; the catalog's is used");
        }

        double mass = setup.mass;
        if (prefab.RigidbodyMassKg is { } bodyMass && Math.Abs(bodyMass - mass) > MassToleranceKg)
        {
            warnings.Warn($"{car.Id}: the prefab's mass {Text(bodyMass)} kg differs from the catalog's {Text(mass)} kg; the catalog's is used");
        }

        double highRange = CarLayout.HighRange(setup.highLowGearsDifferential?.highGearsGearRatio ?? 0, 1);
        DifferentialKind center = Kind(setup.centerDifferential);
        double ground = prefab.Axles.GroundY(radius);
        double? bottom = prefab.BodyBottomY ?? CarLayout.BottomFromBounds(info.carColliderBoundsCenter.y, info.carColliderBounds.y);
        TireDataStandardAsset tireAsset = info.tireAsset;
        var tires = new TireGrip(
            tireAsset.tireSettings.lateralPeakFriction, tireAsset.tireSettings.longitudinalPeakFriction,
            tireAsset.tier1GripModifier, tireAsset.tier2GripModifier, tireAsset.tier3GripModifier);

        var spec = new CarSpec
        {
            Id = car.Id,
            Name = car.Name,
            MassKg = mass,
            TorqueCurve = engine?.TorqueCurve ?? [],
            MaxRpm = engine?.MaxRpm ?? 0,
            SpeedLimitKmh = engine?.SpeedLimitKmh,
            ForwardGearRatios = GearRatios(setup),
            FinalDrive = 1,
            HighRangeRatio = highRange,
            LowRangeRatio = CarLayout.LowRange(setup.highLowGearsDifferential?.lowGearsGearRatio ?? 0, highRange),
            DrivelineEfficiency = prefab.DrivelineEfficiency,
            Drive = CarLayout.Drive(prefab.DrivesSeveralAxles, center),
            CenterDifferential = center,
            InterAxleDifferential = Kind(setup.interAxleDifferential),
            WheelRadiusM = radius,
            TireWidthM = prefab.TireWidthM,
            TireLateralGrip = tires.Lateral(0),
            TireLongitudinalGrip = tires.Longitudinal(0),
            WheelbaseM = prefab.Axles.WheelbaseM,
            TrackWidthM = prefab.Axles.TrackWidthM,
            CogHeightM = prefab.CenterOfMass.Y - ground,
            CogToRearAxleM = prefab.CenterOfMass.Z - prefab.Axles.RearAxleZ,
            GroundClearanceM = bottom is { } bodyBottom ? bodyBottom - ground : 0,
            SuspensionTravelM = info.suspensionSetup.suspensionTravel,
            MaxSteerAngleDeg = setup.steering?.maxSteerAngle ?? 0,
            WinchMaxTensionN = setup.winchMaxTension,
            WinchRangeM = prefab.WinchRangeM,
        };
        return new StockCar(spec, tiers, tires, prefab.WinchRangeM, PartEffects(info));
    }

    public static DifferentialKind Kind(Differential.Settings? differential) => differential?.type switch
    {
        null => DifferentialKind.None,
        Differential.Type.Open => DifferentialKind.Open,
        Differential.Type.Locked => DifferentialKind.Locked,
        _ => DifferentialKind.LimitedSlip,
    };

    private List<EngineData?> EngineTiers(string id, VehicleControllerSetup setup)
    {
        var tiers = new List<EngineData?>();
        var engineTiers = setup.engineTiers;
        for (int tier = 0; tier < (engineTiers?.Length ?? 0); tier++)
        {
            string key = $"{setup.name}|{tier}";
            if (!engineCache.TryGetValue(key, out EngineData? engine))
            {
                EngineTier? source = engineTiers![tier];
                engine = source?.engine is null ? null : engines.Read($"{id} tier {tier}", source.engine, source.speedControl);
                engineCache[key] = engine;
            }

            tiers.Add(engine);
        }

        return tiers;
    }

    private static List<PartEffect> PartEffects(CarInfo info)
    {
        var effects = new List<PartEffect>();
        var parts = info.UpgradesLists?.Parts;
        if (parts is null)
        {
            return effects;
        }

        foreach (VehiclePartSO part in parts)
        {
            if (part?.Effects is not { } partEffects)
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

    private static double[] GearRatios(VehicleControllerSetup setup)
    {
        var ratios = setup.gearbox?.forwardGearRatios;
        return ratios is null ? [] : [.. ratios.Select(ratio => (double)ratio)];
    }

    private static string Text(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);
}
