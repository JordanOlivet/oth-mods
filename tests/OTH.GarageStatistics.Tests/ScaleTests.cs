using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

public class ScaleTests
{
    private const double Precision = 1e-9;

    private static readonly ScaleSample Small = new(
        Stats(topSpeed: 20, powerToWeight: 12, climb: 40, grip: 0.8, stability: 1.0, clearance: 0.2, diameter: 0.7, travel: 0.2, drivetrain: 0),
        Stats(topSpeed: 25, powerToWeight: 16, climb: 45, grip: 1.0, stability: 1.0, clearance: 0.3, diameter: 0.8, travel: 0.2, drivetrain: 0));

    private static readonly ScaleSample Big = new(
        Stats(topSpeed: 30, powerToWeight: 20, climb: 50, grip: 1.2, stability: 1.2, clearance: 0.4, diameter: 0.9, travel: 0.4, drivetrain: 0.8),
        Stats(topSpeed: 36, powerToWeight: 24, climb: 55, grip: 1.4, stability: 1.2, clearance: 0.5, diameter: 1.0, travel: 0.4, drivetrain: 0.8));

    private static PhysicalStats Stats(
        double topSpeed, double powerToWeight, double climb, double grip, double stability,
        double clearance, double diameter, double travel, double drivetrain) => new()
        {
            TopSpeedKmh = topSpeed,
            PowerToWeightKwPerTonne = powerToWeight,
            ClimbAngleDeg = climb,
            LateralGrip = grip,
            StaticStabilityFactor = stability,
            GroundClearanceM = clearance,
            WheelDiameterM = diameter,
            SuspensionTravelM = travel,
            DrivetrainFactor = drivetrain,
        };

    private static StatScale Scale() => StatScale.Build([Small, Big])!;

    [Theory]
    [InlineData(5, 0.5)]
    [InlineData(-3, 0)]
    [InlineData(12, 1)]
    [InlineData(double.NaN, 0)]
    [InlineData(double.PositiveInfinity, 1)]
    public void NormalizesIntoTheRange(double value, double expected)
    {
        Assert.Equal(expected, new StatRange(0, 10).Normalize(value));
    }

    [Fact]
    public void AnEmptyRangePutsEveryNumberAtTheTop()
    {
        Assert.Equal(1, new StatRange(3, 3).Normalize(-100));
        Assert.Equal(0, new StatRange(3, 3).Normalize(double.NaN));
    }

    [Fact]
    public void ScoresRoundHalfAwayFromZero()
    {
        Assert.Equal(13, new StatRange(0, 8).Score(1));
        Assert.Equal(12, new StatRange(0, 8).Score(0.99));
    }

    [Fact]
    public void ARangeSkipsValuesThatAreNotFinite()
    {
        Assert.Equal(new StatRange(1, 4), StatRange.Over([4, double.NaN, 1, double.PositiveInfinity]));
        Assert.Equal(new StatRange(0, 0), StatRange.Over([]));
    }

    [Fact]
    public void NoCarGivesNoScale()
    {
        Assert.Null(StatScale.Build([]));
    }

    [Fact]
    public void SubRangesSpanStockAndMaxedCars()
    {
        StatScale scale = Scale();

        Assert.Equal(new StatRange(0.8, 1.4), scale.LateralGrip);
        Assert.Equal(new StatRange(1.0, 1.2), scale.StaticStabilityFactor);
        Assert.Equal(new StatRange(0.2, 0.5), scale.GroundClearance);
        Assert.Equal(new StatRange(0.7, 1.0), scale.WheelDiameter);
        Assert.Equal(new StatRange(0.2, 0.4), scale.SuspensionTravel);
    }

    [Fact]
    public void BarRangesStartAtThreeQuartersOfTheWeakestStockCar()
    {
        StatScale scale = Scale();

        Assert.Equal(new StatRange(15, 36), scale.TopSpeed);
        Assert.Equal(new StatRange(9, 24), scale.PowerToWeight);
        Assert.Equal(new StatRange(30, 55), scale.ClimbAngle);
        Assert.Equal(0, scale.Handling.Min, Precision);
        Assert.Equal(1, scale.Handling.Max, Precision);
        Assert.Equal(0, scale.Offroad.Min, Precision);
        Assert.Equal(0.97, scale.Offroad.Max, Precision);
    }

    [Fact]
    public void RawScoresWeighTheirParts()
    {
        StatScale scale = Scale();

        // Handling: grip 1.2 is two thirds of 0.8..1.4, stability 1.2 is the top of 1.0..1.2.
        Assert.Equal(0.5 * 2 / 3 + 0.5, scale.RawHandling(Big.Stock), Precision);
        // Off-road: clearance and diameter two thirds up, travel at the top, and the drivetrain factor 0.8.
        Assert.Equal(0.35 * 2 / 3 + 0.25 * 2 / 3 + 0.25 + 0.15 * 0.8, scale.RawOffroad(Big.Stock), Precision);
    }

    [Fact]
    public void DescribesItsBarRangesAsTheLogLineDoes()
    {
        Assert.Equal(
            "top speed 15..36 km/h, power/weight 9..24 kW/t, climb 30..55 deg, handling 0..1, offroad 0..0.97",
            Scale().Describe());
    }

    [Fact]
    public void GivesTheBarsPerformanceIndexAndClass()
    {
        PerformanceBars bars = Scale().Bars(Big.Stock);

        Assert.Equal(new PerformanceBars(71, 73, 80, 83, 79), bars);
        // 100 + 9 × (0.15 × 71 + 0.25 × 73 + 0.25 × 80 + 0.15 × 83 + 0.20 × 79) = 794.35
        Assert.Equal(794, bars.PerformanceIndex);
        Assert.Equal('S', bars.ClassLetter);
    }

    [Theory]
    [InlineData(0, 0, 0, 0, 0, 100)]
    [InlineData(100, 100, 100, 100, 100, 1000)]
    [InlineData(10, 0, 0, 0, 0, 114)]
    [InlineData(0, 0, 0, 10, 0, 114)]
    [InlineData(1, 0, 0, 0, 0, 101)]
    [InlineData(0, 2, 0, 0, 0, 105)]
    [InlineData(0, 0, 0, 0, 5, 109)]
    public void ThePerformanceIndexRoundsHalfAwayFromZero(int top, int acceleration, int climbing, int handling, int offroad, int expected)
    {
        Assert.Equal(expected, new PerformanceBars(top, acceleration, climbing, handling, offroad).PerformanceIndex);
    }

    [Theory]
    [InlineData(100, 'D')]
    [InlineData(499, 'D')]
    [InlineData(500, 'C')]
    [InlineData(579, 'C')]
    [InlineData(580, 'B')]
    [InlineData(649, 'B')]
    [InlineData(650, 'A')]
    [InlineData(759, 'A')]
    [InlineData(760, 'S')]
    [InlineData(1000, 'S')]
    public void ClassesFollowThePerformanceIndex(int performanceIndex, char expected)
    {
        Assert.Equal(expected, PerformanceBars.ClassOf(performanceIndex));
    }
}
