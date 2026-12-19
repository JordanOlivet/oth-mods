using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

public class DisplayFormatTests
{
    private static readonly DisplayFormat Metric = new(Units.Metric);
    private static readonly DisplayFormat Imperial = new(Units.Imperial);

    [Theory]
    [InlineData(2.5, 0, "3")]
    [InlineData(-1.5, 0, "−2")]
    [InlineData(-0.4, 0, "0")]
    [InlineData(-0.04, 1, "0.0")]
    [InlineData(1234.5, 0, "1235")]
    [InlineData(1.25, 1, "1.3")]
    [InlineData(double.NaN, 0, "—")]
    [InlineData(double.NegativeInfinity, 1, "—")]
    public void FormatsNumbers(double value, int decimals, string expected)
    {
        Assert.Equal(expected, DisplayFormat.Number(value, decimals));
    }

    [Theory]
    [InlineData(5, "+5")]
    [InlineData(-3, "−3")]
    [InlineData(0, "")]
    public void FormatsDeltas(int change, string expected)
    {
        Assert.Equal(expected, DisplayFormat.Delta(change));
    }

    [Fact]
    public void FormatsMetricUnits()
    {
        Assert.Equal("136 PS", Metric.Power(100));
        Assert.Equal("300 Nm", Metric.Torque(300));
        Assert.Equal("2000 kg", Metric.Weight(2000));
        Assert.Equal("100 km/h", Metric.Speed(100));
        Assert.Equal("25 cm", Metric.Length(0.25));
        Assert.Equal("−5 cm", Metric.Length(-0.05));
        Assert.Equal("5.1 m", Metric.TurningRadius(5.130127));
        Assert.Equal("5.1 t", Metric.WinchForce(50_000));
        Assert.Equal("30 m", Metric.WinchRange(30));
        Assert.Equal("km/h", Metric.SpeedUnit);
        Assert.Equal("188", Metric.SpeedNumber(188.4956));
    }

    [Fact]
    public void FormatsImperialUnits()
    {
        Assert.Equal("134 hp", Imperial.Power(100));
        Assert.Equal("221 lb-ft", Imperial.Torque(300));
        Assert.Equal("4409 lb", Imperial.Weight(2000));
        Assert.Equal("62 mph", Imperial.Speed(100));
        Assert.Equal("9.8 in", Imperial.Length(0.25));
        Assert.Equal("16.8 ft", Imperial.TurningRadius(5.130127));
        Assert.Equal("11240 lbf", Imperial.WinchForce(50_000));
        Assert.Equal("98 ft", Imperial.WinchRange(30));
        Assert.Equal("mph", Imperial.SpeedUnit);
        Assert.Equal("117", Imperial.SpeedNumber(188.4956));
    }

    [Fact]
    public void DropsTheUnitOfAnUnknownValue()
    {
        Assert.Equal("—", Metric.Power(double.NaN));
        Assert.Equal("—", Imperial.Length(double.PositiveInfinity));
        Assert.Equal("—", DisplayFormat.Angle(double.NaN));
    }

    [Fact]
    public void FormatsAnglesInWholeDegrees()
    {
        Assert.Equal("46°", DisplayFormat.Angle(45.5));
    }

    [Theory]
    [InlineData(0.8, "31.5″ (80 cm)")]
    [InlineData(0.762, "30″ (76 cm)")]
    [InlineData(double.NaN, "—")]
    public void FormatsTiresInInchesAndCentimetres(double diameter, string expected)
    {
        Assert.Equal(expected, DisplayFormat.Tires(diameter));
    }

    [Fact]
    public void TheDrivingTireRowAddsTheWidthWhenKnown()
    {
        Assert.Equal("31.5″ (80 cm) · 25 cm", Metric.TiresWithWidth(0.8, 0.25));
        Assert.Equal("31.5″ (80 cm) · 9.8 in", Imperial.TiresWithWidth(0.8, 0.25));
        Assert.Equal("31.5″ (80 cm)", Metric.TiresWithWidth(0.8, null));
    }

    [Fact]
    public void TheWinchRowShowsForceThenRange()
    {
        Assert.Equal("—", Metric.Winch(0, 30));
        Assert.Equal("—", Metric.Winch(double.NaN, 30));
        Assert.Equal("5.1 t", Metric.Winch(50_000, null));
        Assert.Equal("5.1 t · 30 m", Metric.Winch(50_000, 30));
    }

    [Theory]
    [InlineData(40, "F 40% / R 60%")]
    [InlineData(52.5, "F 53% / R 47%")]
    [InlineData(double.NaN, "—")]
    public void FormatsTheWeightSplit(double front, string expected)
    {
        Assert.Equal(expected, DisplayFormat.WeightSplit(front));
    }

    [Theory]
    [InlineData(DriveKind.TwoWheel, false, false, "4x2")]
    [InlineData(DriveKind.FourWheelPartTime, true, false, "4x4 part-time + low range")]
    [InlineData(DriveKind.FourWheelFullTime, false, false, "4x4 full-time")]
    [InlineData(DriveKind.FourWheelPartTime, true, true, "4x4 PT + low")]
    [InlineData(DriveKind.FourWheelFullTime, false, true, "4x4 FT")]
    public void NamesTheDrivetrain(object drive, bool lowRange, bool shortForm, string expected)
    {
        Assert.Equal(expected, DisplayFormat.Drivetrain((DriveKind)drive, lowRange, shortForm));
    }

    [Theory]
    [InlineData(DifferentialKind.None, "—")]
    [InlineData(DifferentialKind.Open, "Open")]
    [InlineData(DifferentialKind.Locked, "Locked")]
    [InlineData(DifferentialKind.LimitedSlip, "Limited-slip")]
    public void NamesTheDifferential(object differential, string expected)
    {
        Assert.Equal(expected, DisplayFormat.Differential((DifferentialKind)differential));
    }

    [Theory]
    [InlineData("Imperial", Units.Imperial)]
    [InlineData(" imperial ", Units.Imperial)]
    [InlineData("Metric", Units.Metric)]
    [InlineData("Imp", Units.Metric)]
    [InlineData(null, Units.Metric)]
    public void ParsesTheUnitsSetting(string? text, object expected)
    {
        Assert.Equal((Units)expected, DisplayFormat.ParseUnits(text));
    }

    [Theory]
    [InlineData(RowDirection.Higher, "136 PS", "150 PS", RowTone.Gain)]
    [InlineData(RowDirection.Higher, "300 Nm", "280 Nm", RowTone.Loss)]
    [InlineData(RowDirection.Lower, "2000 kg", "2100 kg", RowTone.Loss)]
    [InlineData(RowDirection.Lower, "2000 kg", "1900 kg", RowTone.Gain)]
    [InlineData(RowDirection.Higher, "136 PS", "136 PS", RowTone.Neutral)]
    [InlineData(RowDirection.Higher, "—", "150 PS", RowTone.Neutral)]
    [InlineData(RowDirection.None, "5", "6", RowTone.Neutral)]
    [InlineData(RowDirection.Higher, "−5 cm", "-2 cm", RowTone.Gain)]
    public void TonesAPreviewByItsLeadingNumber(object direction, string current, string preview, object expected)
    {
        Assert.Equal((RowTone)expected, RowTones.Of((RowDirection)direction, current, preview));
    }

    [Theory]
    [InlineData("31.5″ (80 cm)", 31.5)]
    [InlineData("−12 kg", -12.0)]
    [InlineData("4x4 part-time", 4.0)]
    [InlineData("—", null)]
    [InlineData("", null)]
    public void ReadsTheLeadingNumber(string text, double? expected)
    {
        Assert.Equal(expected, RowTones.LeadingNumber(text));
    }
}
