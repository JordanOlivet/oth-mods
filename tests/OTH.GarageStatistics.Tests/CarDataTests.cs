using System.Collections.Generic;
using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>The rules that turn the game's data into a spec: engine sampling, layout, part deltas, the maxed car.</summary>
public class CarDataTests
{
    private const double Precision = 1e-9;

    private static readonly EngineData TierOne = new([new(1000, 300), new(3000, 400), new(5000, 350)], 5500, 120);

    private static readonly TireGrip Tires = new(1.0, 1.1, 0, 0.1, 0.25);

    private static readonly CarSpec Stock = new()
    {
        Id = "Car_Test",
        TorqueCurve = [new(1000, 200), new(3000, 300), new(5000, 250)],
        MaxRpm = 5000,
        SpeedLimitKmh = null,
        TireLateralGrip = 1.0,
        TireLongitudinalGrip = 1.1,
        CogHeightM = 0.8,
        GroundClearanceM = 0.25,
        WinchRangeM = 30,
    };

    private static List<string> Warnings() => [];

    private static PartEffect Effect(EffectKind kind, int tier = 0, double modifier = 0, string typeName = "") =>
        new(kind, tier, modifier, typeName);

    [Theory]
    [InlineData(6000, false, 5000, 6000)]
    [InlineData(6000, true, 5000, 5000)]
    [InlineData(6000, true, 7000, 6000)]
    [InlineData(6000, true, 0, 6000)]
    [InlineData(0, true, 5000, 5000)]
    public void TheRevLimiterCutsInBelowTheMaxRpm(double maxRpm, bool limiter, double limiterMax, double expected)
    {
        Assert.Equal(expected, EngineCurve.EffectiveMaxRpm(maxRpm, limiter, limiterMax));
    }

    [Fact]
    public void SamplesFromIdleInStepsOfAtLeastAHundredRpmThenAtTheMax()
    {
        double[] rpms = [.. EngineCurve.SampleRpms(800, 1050)];

        Assert.Equal([800.0, 900.0, 1000.0, 1050.0], rpms);
    }

    [Fact]
    public void SamplesAWideRangeIn4096Steps()
    {
        double[] rpms = [.. EngineCurve.SampleRpms(0, 819_000)];

        Assert.Equal(4096, rpms.Length);
        Assert.Equal(200, rpms[1]);
        Assert.Equal(819_000, rpms[^1]);
    }

    [Fact]
    public void AnIdleAboveTheMaxStartsAtTheMax()
    {
        Assert.Equal([3000.0], EngineCurve.SampleRpms(4000, 3000));
    }

    [Fact]
    public void KeepsAUsableCurveAndDropsAPoorOne()
    {
        TorquePoint[] good = [new(1000, 100), new(2000, double.NaN), new(3000, 150), new(4000, 120)];
        TorquePoint[] tooShort = [new(1000, 100), new(2000, double.NaN), new(3000, 150)];
        TorquePoint[] flat = [new(1000, 0), new(2000, -5), new(3000, 0)];

        Assert.Equal(3, EngineCurve.Usable(good).Count);
        Assert.Empty(EngineCurve.Usable(tooShort));
        Assert.Empty(EngineCurve.Usable(flat));
    }

    [Fact]
    public void ConvertsTheSpeedLimitWhenTheLimiterIsOn()
    {
        Assert.Equal(36.0, EngineCurve.SpeedLimitKmh(true, 10)!.Value, Precision);
        Assert.Null(EngineCurve.SpeedLimitKmh(false, 10));
    }

    [Theory]
    [InlineData(4.1, 1, 4.1)]
    [InlineData(0, 1, 1)]
    [InlineData(-2, 3.5, 3.5)]
    public void TakesTheHighRangeOrItsFallback(double high, double fallback, double expected)
    {
        Assert.Equal(expected, CarLayout.HighRange(high, fallback));
    }

    [Fact]
    public void HasALowRangeOnlyWhenItDiffers()
    {
        Assert.Equal(9.5, CarLayout.LowRange(9.5, 4));
        Assert.Null(CarLayout.LowRange(0, 4));
        Assert.Null(CarLayout.LowRange(4.00005, 4));
    }

    [Theory]
    [InlineData(false, DifferentialKind.Open, DriveKind.TwoWheel)]
    [InlineData(true, DifferentialKind.None, DriveKind.FourWheelPartTime)]
    [InlineData(true, DifferentialKind.Locked, DriveKind.FourWheelPartTime)]
    [InlineData(true, DifferentialKind.Open, DriveKind.FourWheelFullTime)]
    [InlineData(true, DifferentialKind.LimitedSlip, DriveKind.FourWheelFullTime)]
    public void TellsTheDriveKind(bool severalAxles, object center, object expected)
    {
        Assert.Equal((DriveKind)expected, CarLayout.Drive(severalAxles, (DifferentialKind)center));
    }

    [Fact]
    public void PlacesTheAxlesFromTheirWheels()
    {
        AxleLayout axles = CarLayout.Axles(new(-0.8, 0.5, 1.4), new(0.8, 0.5, 1.6), new(-0.8, 0.3, -1.0), new(0.8, 0.3, -1.0));

        Assert.Equal(2.5, axles.WheelbaseM, Precision);
        Assert.Equal(1.6, axles.TrackWidthM, Precision);
        Assert.Equal(-1.0, axles.RearAxleZ, Precision);
        Assert.Equal(0.4, axles.MeanMountHeightY, Precision);
        Assert.Equal(0.0, axles.GroundY(0.4), Precision);
    }

    [Fact]
    public void FindsTheLowestCorner()
    {
        Assert.Equal(-0.2, CarLayout.LowestY([new(0, 0.3, 0), new(1, -0.2, 0), new(0, 0.1, 2)]));
        Assert.Null(CarLayout.LowestY([]));
    }

    [Fact]
    public void TakesTheBodyBottomFromTheBoundsWhenTheyHaveAHeight()
    {
        Assert.Equal(0.25, CarLayout.BottomFromBounds(1.0, 1.5));
        Assert.Null(CarLayout.BottomFromBounds(1.0, 0));
    }

    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(-1, 0.0)]
    [InlineData(1, 0.1)]
    [InlineData(2, 0.25)]
    [InlineData(5, 0.25)]
    public void PicksTheGripModifierOfATier(int tier, double expected)
    {
        Assert.Equal(expected, Tires.Modifier(tier));
        Assert.Equal(1.0 + expected, Tires.Lateral(tier), Precision);
        Assert.Equal(1.1 + expected, Tires.Longitudinal(tier), Precision);
    }

    [Fact]
    public void MergesDeltasLaterWinsAndLiftsAddUp()
    {
        var earlier = new SpecDelta { LateralGrip = 1.2, LiftRaiseM = 0.05, UnderbodyProtection = true, WinchRangeM = 40 };
        var later = new SpecDelta { LateralGrip = 1.3, LiftRaiseM = 0.1, Engine = TierOne };

        SpecDelta merged = SpecDelta.Merge(earlier, later);

        Assert.Equal(1.3, merged.LateralGrip);
        Assert.Equal(0.15, merged.LiftRaiseM, Precision);
        Assert.True(merged.UnderbodyProtection);
        Assert.Equal(40, merged.WinchRangeM);
        Assert.Same(TierOne, merged.Engine);
    }

    [Fact]
    public void AnEmptyDeltaChangesNothing()
    {
        Assert.True(new SpecDelta().IsEmpty);
        Assert.False(new SpecDelta { WaterResistance = true }.IsEmpty);
        Assert.Equal(Stock, new SpecDelta().ApplyTo(Stock));
    }

    [Fact]
    public void AppliesADelta()
    {
        var delta = new SpecDelta
        {
            Engine = TierOne,
            LateralGrip = 1.25,
            LongitudinalGrip = 1.35,
            LiftRaiseM = 0.1,
            WinchRangeM = 45,
            UnderbodyProtection = true,
            WaterResistance = true,
        };

        CarSpec car = delta.ApplyTo(Stock);

        Assert.Same(TierOne.TorqueCurve, car.TorqueCurve);
        Assert.Equal(5500, car.MaxRpm);
        Assert.Equal(120, car.SpeedLimitKmh);
        Assert.Equal(1.25, car.TireLateralGrip);
        Assert.Equal(1.35, car.TireLongitudinalGrip);
        Assert.Equal(0.9, car.CogHeightM, Precision);
        Assert.Equal(0.35, car.GroundClearanceM, Precision);
        Assert.Equal(45, car.WinchRangeM);
        Assert.True(car.HasUnderbodyProtection);
        Assert.True(car.HasWaterResistance);
    }

    [Fact]
    public void AnEngineWithoutLimiterRemovesTheSpeedLimit()
    {
        CarSpec limited = Stock with { SpeedLimitKmh = 80 };

        Assert.Null(new SpecDelta { Engine = TierOne with { SpeedLimitKmh = null } }.ApplyTo(limited).SpeedLimitKmh);
    }

    [Fact]
    public void ALiftRaisesByThreeQuartersOfItsModifierOverTheMountedOne()
    {
        Assert.Equal(0.075, SpecDelta.LiftRaise(0.2, 0.1), Precision);
    }

    [Fact]
    public void TheMaxedCarTakesTheBestOfEveryPart()
    {
        List<string> warnings = Warnings();
        PartEffect[] effects =
        [
            Effect(EffectKind.Engine, tier: 1), Effect(EffectKind.Engine, tier: 0),
            Effect(EffectKind.Wheel, tier: 1), Effect(EffectKind.Wheel, tier: 2),
            Effect(EffectKind.Lift, modifier: 0.1), Effect(EffectKind.Lift, modifier: 0.2),
            Effect(EffectKind.Winch, modifier: 1.5), Effect(EffectKind.Winch, modifier: 1.2),
            Effect(EffectKind.Protection), Effect(EffectKind.WaterResistance), Effect(EffectKind.Neutral),
        ];

        SpecDelta delta = MaxedCar.Delta(Stock, effects, [null, TierOne], Tires, 30, warnings);

        Assert.Same(TierOne, delta.Engine);
        Assert.Equal(1.25, delta.LateralGrip!.Value, Precision);
        Assert.Equal(1.35, delta.LongitudinalGrip!.Value, Precision);
        Assert.Equal(0.15, delta.LiftRaiseM, Precision);
        Assert.Equal(45, delta.WinchRangeM!.Value, Precision);
        Assert.True(delta.UnderbodyProtection);
        Assert.True(delta.WaterResistance);
        Assert.Empty(warnings);
    }

    [Fact]
    public void TheMaxedCarWithoutPartsIsTheStockCar()
    {
        Assert.True(MaxedCar.Delta(Stock, [Effect(EffectKind.Neutral)], [TierOne], Tires, 30, Warnings()).IsEmpty);
    }

    [Fact]
    public void TheMaxedCarClampsAnEngineTierTheCarLacks()
    {
        List<string> warnings = Warnings();

        SpecDelta delta = MaxedCar.Delta(Stock, [Effect(EffectKind.Engine, tier: 3)], [null, TierOne], Tires, 30, warnings);

        Assert.Same(TierOne, delta.Engine);
        Assert.Equal("Car_Test: maxed car: engine tier 3 wanted, the car's last is 1; tier 1 used", Assert.Single(warnings));
    }

    [Fact]
    public void TheMaxedCarLeavesOutWhatItCannotCompute()
    {
        List<string> warnings = Warnings();
        PartEffect[] effects =
        [
            Effect(EffectKind.Engine, tier: 1), Effect(EffectKind.Winch, modifier: 2),
            Effect(EffectKind.Unknown, typeName: "HornEffect"), Effect(EffectKind.Unknown, typeName: "HornEffect"),
        ];

        SpecDelta delta = MaxedCar.Delta(Stock, effects, [TierOne, null], Tires, null, warnings);

        Assert.True(delta.IsEmpty);
        Assert.Equal(
            [
                "Car_Test: maxed car: effect type HornEffect is unknown, left out",
                "Car_Test: maxed car: engine tier 1 has no torque curve; engine left out",
                "Car_Test: maxed car: winch modifier 2 on a prefab range of none; winch range left out",
            ],
            warnings);
    }

    [Fact]
    public void TheMaxedCarWithNoEngineTierKeepsTheStockEngine()
    {
        List<string> warnings = Warnings();

        Assert.Null(MaxedCar.Delta(Stock, [Effect(EffectKind.Engine, tier: 1)], [], Tires, 30, warnings).Engine);
        Assert.Single(warnings);
    }

    [Fact]
    public void AScaleSampleSanitizesBothForms()
    {
        var fixes = new List<string>();
        CarSpec stock = Stock with { MassKg = 2000, WheelRadiusM = 0.4, ForwardGearRatios = [4], HighRangeRatio = 4, TrackWidthM = double.NaN };

        ScaleSample sample = ScaleSample.Of(stock, new SpecDelta { Engine = TierOne }, fixes);

        Assert.Equal(0, sample.Stock.StaticStabilityFactor);
        Assert.Equal(2, fixes.Count(fix => fix.Contains("track width", System.StringComparison.Ordinal)));
        Assert.Equal(400, sample.Maxed.PeakTorqueNm);
        Assert.Equal(300, sample.Stock.PeakTorqueNm);
    }
}
