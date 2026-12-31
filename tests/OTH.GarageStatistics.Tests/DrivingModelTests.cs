using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>
/// The Driving tab's model (spec 4.8, 6.9, 6.11) for the test car: wheelbase 2.5 m, track 1.6 m, CoG 0.8 m high and 1 m
/// ahead of the rear axle, steering 30°, a 0.4 m wheel, gears 4/2/1 behind a low range of 10 and a high range of 4, 5000 rpm.
/// </summary>
public class DrivingModelTests
{
    private static readonly DisplayFormat Metric = new(Units.Metric, CardTexts.English);

    private static DrivingModel Driving(CarSpec car, CarSpec? preview = null, CarSpec? compare = null, DisplayFormat? format = null) =>
        DrivingModels.Of(
            car, PhysicalStatsCalculator.Compute(car), format ?? Metric,
            preview is null ? null : (preview, PhysicalStatsCalculator.Compute(preview)),
            compare is null ? null : (compare, PhysicalStatsCalculator.Compute(compare)));

    [Fact]
    public void GivesTheTipOverAnglesAndTheDrivingRows()
    {
        DrivingModel driving = Driving(CardTestCars.Car);
        Assert.Equal(
            [("TipSide", "Side", "45°"), ("TipUphill", "Uphill", "51°"), ("TipDownhill", "Downhill", "62°")],
            driving.TipRows.Select(row => (row.Key, row.Label, row.Value)));
        Assert.Equal(
            [
                ("Ground clearance", "25 cm"), ("Tires", "31.5″ (80 cm)"), ("Drivetrain", "4x4 part-time + low range"), ("Center diff", "—"),
                ("Inter-axle diff", "—"), ("Turning radius", "5.1 m"), ("Winch", "—"),
            ],
            driving.Rows.Select(row => (row.Label, row.Value)));
    }

    [Fact]
    public void GivesTheTireWidthTheDifferentialsAndTheWinchWhenTheCarHasThem()
    {
        CarSpec car = CardTestCars.Car with
        {
            TireWidthM = 0.3,
            CenterDifferential = DifferentialKind.LimitedSlip,
            InterAxleDifferential = DifferentialKind.Locked,
            WinchMaxTensionN = 49033.25,
            WinchRangeM = 30,
        };
        string[] values = [.. Driving(car).Rows.Select(row => row.Value)];
        Assert.Equal(["31.5″ (80 cm) · 30 cm", "Limited-slip", "Locked", "5.0 t · 30 m"], new[] { values[1], values[3], values[4], values[6] });
    }

    [Fact]
    public void GivesOneChipPerGearLowRangeFirstAndTheSpeedUnitInTheHeading()
    {
        DrivingModel driving = Driving(CardTestCars.Car);
        Assert.Equal(
            [("1L", "19"), ("2L", "38"), ("3L", "75"), ("1H", "47"), ("2H", "94"), ("3H", "188")],
            driving.Gears.Select(chip => (chip.Label, chip.Value)));
        Assert.Equal("MAX SPEED PER GEAR (km/h)", driving.GearHeading);
        Assert.Equal("MAX SPEED PER GEAR (mph)", Driving(CardTestCars.Car, format: new DisplayFormat(Units.Imperial, CardTexts.English)).GearHeading);
    }

    [Fact]
    public void LeavesTheUnitOutOfTheHeadingWithoutAGear()
    {
        DrivingModel driving = Driving(CardTestCars.Car with { ForwardGearRatios = [] });
        Assert.Empty(driving.Gears);
        Assert.Equal("MAX SPEED PER GEAR", driving.GearHeading);
    }

    [Fact]
    public void GivesTheSchematicItsGeometryHeightAndWeightSplit()
    {
        SchematicModel schematic = Driving(CardTestCars.Car).Schematic;
        Assert.Equal((2.5, 0.4, 0.8, 1.0), (schematic.WheelbaseM, schematic.WheelRadiusM, schematic.CogHeightM, schematic.CogToRearAxleM));
        Assert.Equal("80 cm", schematic.HeightText);
        Assert.Equal("F 40% / R 60%", schematic.WeightSplit);
        Assert.Null(schematic.PreviewCogHeightM);
        Assert.Null(schematic.PreviewHeightText);
    }

    [Fact]
    public void ShowsAPreviewThatChangesTheCogHeightTheAnglesAndTheClearance()
    {
        DrivingModel driving = Driving(CardTestCars.Car, CardTestCars.Car with { CogHeightM = 0.9, GroundClearanceM = 0.35 });
        Assert.Equal(0.9, driving.Schematic.PreviewCogHeightM);
        Assert.Equal("90 cm", driving.Schematic.PreviewHeightText);
        Assert.Equal("42°", driving.TipRows[0].Preview);
        DataRow clearance = driving.Rows[0];
        Assert.Equal(("25 cm", "35 cm", RowTone.Neutral), (clearance.Value, clearance.Preview, clearance.Tone));
        Assert.Null(driving.Rows[1].Preview);
        Assert.All(driving.Gears, chip => Assert.Null(chip.Preview));
    }

    [Fact]
    public void ShowsAPreviewOfTheGearSpeedsWithoutMovingTheCog()
    {
        DrivingModel driving = Driving(CardTestCars.Car, CardTestCars.Car with { MaxRpm = 6000 });
        Assert.Equal(["23", "45", "90", "57", "113", "226"], driving.Gears.Select(chip => chip.Preview));
        Assert.Null(driving.Schematic.PreviewCogHeightM);
        Assert.All(driving.TipRows, row => Assert.Null(row.Preview));
    }

    [Fact]
    public void ComparesEveryRowAndTheGearsTheComparedCarHas()
    {
        CarSpec compared = CardTestCars.Car with { Drive = DriveKind.TwoWheel, LowRangeRatio = null, ForwardGearRatios = [4, 2], TrackWidthM = 1.8 };
        DrivingModel driving = Driving(CardTestCars.Car, compare: compared);
        Assert.Equal(("4x4 PT + low", "4x2"), (driving.Rows[2].Value, driving.Rows[2].Compare));
        Assert.Equal(("25 cm", "25 cm"), (driving.Rows[0].Value, driving.Rows[0].Compare));
        Assert.Equal("48°", driving.TipRows[0].Compare);
        Assert.Equal(driving.TipRows[1].Value, driving.TipRows[1].Compare);
        Assert.Equal([null, null, null, "47", "94", null], driving.Gears.Select(chip => chip.Compare));
    }

    [Fact]
    public void CarriesTheDrivingModelInTheCardModel()
    {
        CardModel model = CardModels.Of(CardTestCars.Car, new StatScale(), Metric, "Test", null, false, null, false);
        Assert.Equal(7, model.Driving.Rows.Count);
        Assert.Equal("F 40% / R 60%", model.Driving.Schematic.WeightSplit);
    }
}
