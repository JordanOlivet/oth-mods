using System;
using System.Collections.Generic;
using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

public class PhysicalStatsTests
{
    private const double Precision = 1e-6;

    /// <summary>
    /// A car whose numbers come out round by hand: 5000 rpm on a 0.4 m wheel make 240π km/h per unit of ratio,
    /// so the gears 4, 2, 1 give 6π, 12π, 24π km/h in low range (10) and 15π, 30π, 60π in high range (4).
    /// </summary>
    private static readonly CarSpec Car = new()
    {
        Id = "Car_Test",
        Name = "Test",
        MassKg = 2000,
        TorqueCurve = [new(1000, 200), new(3000, 300), new(5000, 250)],
        MaxRpm = 5000,
        ForwardGearRatios = [4, 2, 1],
        FinalDrive = 1,
        HighRangeRatio = 4,
        LowRangeRatio = 10,
        DrivelineEfficiency = 0.9,
        Drive = DriveKind.FourWheelPartTime,
        CenterDifferential = DifferentialKind.None,
        InterAxleDifferential = DifferentialKind.Open,
        WheelRadiusM = 0.4,
        TireLateralGrip = 1.0,
        TireLongitudinalGrip = 1.2,
        WheelbaseM = 2.5,
        TrackWidthM = 1.6,
        CogHeightM = 0.8,
        CogToRearAxleM = 1.0,
        GroundClearanceM = 0.25,
        SuspensionTravelM = 0.3,
        MaxSteerAngleDeg = 30,
        WinchMaxTensionN = 50_000,
        WinchRangeM = 30,
    };

    private static PhysicalStats Stats(CarSpec spec) => PhysicalStatsCalculator.Compute(spec);

    private static List<string> Fixes(CarSpec spec, out CarSpec sanitized)
    {
        var fixes = new List<string>();
        sanitized = SpecSanitizer.Sanitize(spec, fixes);
        return fixes;
    }

    [Fact]
    public void InterpolatesTheTorqueCurveAndHoldsItsEnds()
    {
        Assert.Equal(200, PhysicalStatsCalculator.TorqueAt(Car.TorqueCurve, 500));
        Assert.Equal(250, PhysicalStatsCalculator.TorqueAt(Car.TorqueCurve, 2000));
        Assert.Equal(275, PhysicalStatsCalculator.TorqueAt(Car.TorqueCurve, 4000));
        Assert.Equal(250, PhysicalStatsCalculator.TorqueAt(Car.TorqueCurve, 9000));
        Assert.Equal(0, PhysicalStatsCalculator.TorqueAt([], 3000));
    }

    [Fact]
    public void FindsThePeaksOnTheSampledCurve()
    {
        PhysicalStats stats = Stats(Car);

        Assert.Equal(300, stats.PeakTorqueNm);
        Assert.Equal(3000, stats.PeakTorqueRpm);
        // Power keeps rising to the max rpm on this curve: 250 Nm at 5000 rpm.
        Assert.Equal(250 * 5000 * Math.PI / 30 / 1000, stats.PeakPowerKw, Precision);
        Assert.Equal(5000, stats.PeakPowerRpm);
        Assert.Equal(65.449847, stats.PowerToWeightKwPerTonne, Precision);
    }

    [Fact]
    public void KeepsTheFirstSampleOfATorquePlateau()
    {
        PhysicalStats stats = Stats(Car with { TorqueCurve = [new(1000, 300), new(4000, 300)], MaxRpm = 4000 });

        Assert.Equal(1000, stats.PeakTorqueRpm);
    }

    [Fact]
    public void GivesNoPeakForAnEmptyCurve()
    {
        PhysicalStats stats = Stats(Car with { TorqueCurve = [] });

        Assert.Equal(0, stats.PeakPowerKw);
        Assert.Equal(0, stats.PeakTorqueNm);
    }

    [Fact]
    public void ListsGearSpeedsLowRangeFirst()
    {
        PhysicalStats stats = Stats(Car);

        Assert.Equal("1L|2L|3L|1H|2H|3H", string.Join('|', stats.GearSpeeds.Select(speed => speed.Label)));
        double[] expected = [6 * Math.PI, 12 * Math.PI, 24 * Math.PI, 15 * Math.PI, 30 * Math.PI, 60 * Math.PI];
        Assert.Equal(expected, stats.GearSpeeds.Select(speed => speed.Kmh), new Tolerance(Precision));
        Assert.Equal(60 * Math.PI, stats.TopSpeedKmh, Precision);
    }

    [Fact]
    public void TopSpeedComesFromTheHighRangeOnly()
    {
        PhysicalStats stats = Stats(Car with { HighRangeRatio = 20, LowRangeRatio = 4 });

        Assert.Equal(12 * Math.PI, stats.TopSpeedKmh, Precision);
    }

    [Fact]
    public void CapsGearSpeedsAtTheSpeedLimit()
    {
        PhysicalStats stats = Stats(Car with { SpeedLimitKmh = 50 });

        Assert.Equal(12 * Math.PI, stats.GearSpeeds[1].Kmh, Precision);
        Assert.Equal(50, stats.GearSpeeds[2].Kmh);
        Assert.Equal(50, stats.GearSpeeds[4].Kmh);
        Assert.Equal(50, stats.TopSpeedKmh);
    }

    [Fact]
    public void ClimbIsBoundByGripWhenTheEngineCouldLiftTheCar()
    {
        // In low range the wheels push 27 kN against 19.6 kN of weight: the tires give up first.
        Assert.Equal(50.194429, Stats(Car).ClimbAngleDeg, Precision);
    }

    [Fact]
    public void ClimbIsBoundByTorqueInHighRange()
    {
        // 300 Nm × 4 × 4 × 0.9 / 0.4 m = 10.8 kN against 2000 kg × 9.81.
        Assert.Equal(33.398488, Stats(Car with { LowRangeRatio = null }).ClimbAngleDeg, Precision);
    }

    [Fact]
    public void ClimbIsZeroWithoutGears()
    {
        Assert.Equal(0, Stats(Car with { ForwardGearRatios = [] }).ClimbAngleDeg);
    }

    [Fact]
    public void ComputesTheGeometry()
    {
        PhysicalStats stats = Stats(Car);

        Assert.Equal(1.0, stats.StaticStabilityFactor, Precision);
        Assert.Equal(40, stats.FrontWeightPercent, Precision);
        Assert.Equal(45, stats.TipSideDeg, Precision);
        Assert.Equal(51.340192, stats.TipUphillDeg, Precision);
        Assert.Equal(61.927513, stats.TipDownhillDeg, Precision);
        Assert.Equal(5.130127, stats.TurningRadiusM, Precision);
        Assert.Equal(0.8, stats.WheelDiameterM, Precision);
        Assert.Equal(1.0, stats.LateralGrip);
        Assert.Equal(0.25, stats.GroundClearanceM);
        Assert.Equal(0.3, stats.SuspensionTravelM);
    }

    [Fact]
    public void ClampsTheWeightShareAndTheTipAngles()
    {
        PhysicalStats stats = Stats(Car with { CogToRearAxleM = -0.5 });

        Assert.Equal(0, stats.FrontWeightPercent);
        Assert.Equal(0, stats.TipUphillDeg);
    }

    [Theory]
    [InlineData(DriveKind.TwoWheel, true, DifferentialKind.Locked, 0)]
    [InlineData(DriveKind.FourWheelPartTime, true, DifferentialKind.None, 0.8)]
    [InlineData(DriveKind.FourWheelPartTime, false, DifferentialKind.None, 0.5)]
    [InlineData(DriveKind.FourWheelFullTime, false, DifferentialKind.Locked, 0.7)]
    [InlineData(DriveKind.FourWheelPartTime, true, DifferentialKind.Locked, 1.0)]
    public void ScoresTheDrivetrain(object drive, bool lowRange, object center, double expected)
    {
        CarSpec spec = Car with { Drive = (DriveKind)drive, LowRangeRatio = lowRange ? 10 : null, CenterDifferential = (DifferentialKind)center };

        Assert.Equal(expected, Stats(spec).DrivetrainFactor, Precision);
    }

    [Fact]
    public void ALockedInterAxleDifferentialCountsAsWell()
    {
        CarSpec spec = Car with { LowRangeRatio = null, InterAxleDifferential = DifferentialKind.Locked };

        Assert.Equal(0.7, Stats(spec).DrivetrainFactor, Precision);
    }

    [Fact]
    public void SanitizingASoundSpecChangesNothing()
    {
        List<string> fixes = Fixes(Car, out CarSpec sanitized);

        Assert.Empty(fixes);
        Assert.Equal(Car.TorqueCurve, sanitized.TorqueCurve);
        Assert.Equal(Car.MaxRpm, sanitized.MaxRpm);
        Assert.Equal(Car.LowRangeRatio, sanitized.LowRangeRatio);
    }

    [Fact]
    public void SanitizingDropsBadCurvePointsAndSortsByRpm()
    {
        CarSpec spec = Car with { TorqueCurve = [new(3000, 300), new(2000, double.NaN), new(1000, 200), new(double.PositiveInfinity, 1)] };

        List<string> fixes = Fixes(spec, out CarSpec sanitized);

        Assert.Equal([new TorquePoint(1000, 200), new TorquePoint(3000, 300)], sanitized.TorqueCurve);
        Assert.Equal("Car_Test: torque curve: 2 point(s) with a non-finite value dropped", Assert.Single(fixes));
    }

    [Fact]
    public void SanitizingDropsGearRatiosThatAreNotPositive()
    {
        List<string> fixes = Fixes(Car with { ForwardGearRatios = [4, 0, -1, double.NaN, 2] }, out CarSpec sanitized);

        Assert.Equal([4.0, 2.0], sanitized.ForwardGearRatios);
        Assert.Single(fixes);
    }

    [Theory]
    [InlineData(double.NaN, 5000)]
    [InlineData(0, 5000)]
    [InlineData(-10, 5000)]
    [InlineData(250_000, 100_000)]
    public void SanitizingMakesTheMaxRpmUsable(double maxRpm, double expected)
    {
        List<string> fixes = Fixes(Car with { MaxRpm = maxRpm }, out CarSpec sanitized);

        Assert.Equal(expected, sanitized.MaxRpm);
        Assert.Single(fixes);
    }

    [Fact]
    public void AMaxRpmWithoutCurveFallsBackToOne()
    {
        Fixes(Car with { MaxRpm = double.NaN, TorqueCurve = [] }, out CarSpec sanitized);

        Assert.Equal(1, sanitized.MaxRpm);
    }

    [Fact]
    public void SanitizingZeroesRequiredFieldsAndForgetsOptionalOnes()
    {
        CarSpec spec = Car with { MassKg = double.NaN, CogHeightM = double.NegativeInfinity, LowRangeRatio = double.NaN, WinchRangeM = double.NaN };

        List<string> fixes = Fixes(spec, out CarSpec sanitized);

        Assert.Equal(0, sanitized.MassKg);
        Assert.Equal(0, sanitized.CogHeightM);
        Assert.Null(sanitized.LowRangeRatio);
        Assert.Null(sanitized.WinchRangeM);
        Assert.Equal(
            ["Car_Test: mass NaN, 0 used", "Car_Test: low range ratio NaN, taken as unknown", "Car_Test: CoG height -Infinity, 0 used", "Car_Test: winch range NaN, taken as unknown"],
            fixes);
    }

    private sealed class Tolerance(double precision) : IEqualityComparer<double>
    {
        public bool Equals(double x, double y) => Math.Abs(x - y) <= precision;

        public int GetHashCode(double obj) => 0;
    }
}
