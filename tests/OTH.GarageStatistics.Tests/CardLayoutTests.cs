using System.Collections.Generic;
using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>
/// The card's layout at fs = 20, where the spec's sizes come out as: bar row 31, spec row 28, pill 29, title band 25,
/// name band 30, header 55, gap 12, PI width 68, badge 38. A fake font gives 10 units per character.
/// </summary>
public class CardLayoutTests
{
    private const double Precision = 1e-9;

    private static readonly Rgba Primary = new(0.9, 0.9, 0.9);

    private static readonly CardModel Model = new()
    {
        CarName = "Le Brick",
        PerformanceIndex = 512,
        ClassLetter = 'C',
        Bars = [new("TopSpeed", "Top Speed", 50), new("Acceleration", "Acceleration", 0), new("Climbing", "Climbing", 100),
            new("Handling", "Handling", 120), new("Offroad", "Off-road", 25)],
        Rows = [new("Power", "Power", "178 PS"), new("Torque", "Torque", "300 Nm"), new("Weight", "Weight", "2000 kg"),
            new("Drivetrain", "Drivetrain", "4x2"), new("Gears", "Gears", "3"), new("Tires", "Tires", "31.5″ (80 cm)")],
    };

    private static double Measure(string text, TextStyle style) => 10 * text.Length;

    private static CardDisplay Layout(CardModel model) => CardLayout.Build(model, CardMetrics.For(20), Primary, Measure);

    private static CardElement Element(CardDisplay display, string name) => Assert.Single(display.Elements, element => element.Name == name);

    private static (string Text, Rgba Color) Shown(CardDisplay display, string name)
    {
        var text = (CardText)Element(display, name);
        return (text.Text, text.Color);
    }

    private static void AssertRect(CardRect expected, CardRect actual)
    {
        Assert.Equal(expected.X, actual.X, Precision);
        Assert.Equal(expected.Y, actual.Y, Precision);
        Assert.Equal(expected.Width, actual.Width, Precision);
        Assert.Equal(expected.Height, actual.Height, Precision);
    }

    [Theory]
    [InlineData(14, 18)]
    [InlineData(20, 20)]
    [InlineData(30, 22)]
    [InlineData(double.NaN, 18)]
    [InlineData(double.PositiveInfinity, 18)]
    public void ClampsTheBodySize(double gameSize, double fs)
    {
        Assert.Equal(fs, CardMetrics.For(gameSize).Fs);
    }

    [Fact]
    public void DerivesItsSizesFromTheBodySize()
    {
        CardMetrics metrics = CardMetrics.For(20);
        Assert.Equal([31, 28, 29, 25, 30, 55, 12], new[] { metrics.BarRow, metrics.SpecRow, metrics.PillHeight, metrics.TitleBand, metrics.NameBand, metrics.Header, metrics.Gap });
        Assert.Equal(26, CardMetrics.For(18).Units(1.45)); // 26.1
        Assert.Equal(11, CardMetrics.For(18).Units(0.6)); // 10.8
    }

    [Fact]
    public void PlacesTheTabsAtTheTopLeft()
    {
        CardDisplay display = Layout(Model);
        AssertRect(new CardRect(22, 22, 130, 23), Element(display, "Tab.Performance").Rect);
        AssertRect(new CardRect(158, 22, 90, 23), Element(display, "Tab.Driving").Rect);
        Assert.Equal(CardColors.Accent, ((CardBox)Element(display, "Tab.Performance")).Color);
        Assert.Equal(CardColors.InactiveTab, ((CardBox)Element(display, "Tab.Driving")).Color);
        var label = (CardText)Element(display, "Tab.Performance.Label");
        Assert.Equal(CardColors.Ink, label.Color);
        Assert.Equal(new TextStyle(CardFont.Title, 0.78 * 20, 3), label.Style);
        Assert.Equal(Primary, ((CardText)Element(display, "Tab.Driving.Label")).Color);
    }

    [Fact]
    public void PlacesTheNameTheClassBadgeAndThePerformanceIndexInTheHeader()
    {
        CardDisplay display = Layout(Model);
        AssertRect(new CardRect(22, 47, 415, 30), Element(display, "Header.Name").Rect);
        AssertRect(new CardRect(449, 30.5, 38, 38), Element(display, "Header.Class").Rect);
        AssertRect(new CardRect(495, 30.5, 68, 38), Element(display, "Header.PI").Rect);
        Assert.Equal("C", ((CardText)Element(display, "Header.Class.Letter")).Text);
        Assert.Equal("512", ((CardText)Element(display, "Header.PI")).Text);
        Assert.Equal(TextAlign.Right, ((CardText)Element(display, "Header.PI")).Align);
    }

    [Fact]
    public void DrawsEachBarWithItsTrackAndFill()
    {
        CardDisplay display = Layout(Model);
        AssertRect(new CardRect(22, 89, 162, 31), Element(display, "Bar.TopSpeed.Name").Rect);
        AssertRect(new CardRect(519, 89, 44, 31), Element(display, "Bar.TopSpeed.Value").Rect);
        AssertRect(new CardRect(192, 99.5, 319, 10), Element(display, "Bar.TopSpeed.Track").Rect);
        AssertRect(new CardRect(192, 99.5, 159.5, 10), Element(display, "Bar.TopSpeed.Fill").Rect);
        Assert.Equal(120, Element(display, "Bar.Acceleration.Name").Rect.Y);
        Assert.DoesNotContain(display.Elements, element => element.Name == "Bar.Acceleration.Fill");
        Assert.Equal(319, Element(display, "Bar.Handling.Fill").Rect.Width, Precision);
        Assert.Equal("Off-road", ((CardText)Element(display, "Bar.Offroad.Name")).Text);
    }

    [Fact]
    public void KeepsTheChangeColumnWhenAPreviewIsPossible()
    {
        CardDisplay display = Layout(Model with { PreviewPossible = true });
        AssertRect(new CardRect(453, 89, 44, 31), Element(display, "Bar.TopSpeed.Value").Rect);
        Assert.Equal(253, Element(display, "Bar.TopSpeed.Track").Rect.Width, Precision);
    }

    [Fact]
    public void PlacesTheDataRowsUnderTheDivider()
    {
        CardDisplay display = Layout(Model);
        AssertRect(new CardRect(22, 252.4, 541, 2), Element(display, "Divider.Performance").Rect);
        AssertRect(new CardRect(22, 262.8, 206, 28), Element(display, "Row.Power.Name").Rect);
        AssertRect(new CardRect(228, 262.8, 335, 28), Element(display, "Row.Power.Value").Rect);
        var value = (CardText)Element(display, "Row.Tires.Value");
        Assert.Equal("31.5″ (80 cm)", value.Text);
        Assert.True(value.AutoShrink && value.Rich);
        Assert.Equal(CardColors.Dim(Primary), ((CardText)Element(display, "Row.Power.Name")).Color);
        Assert.Equal(452.8, display.Height, Precision);
    }

    [Fact]
    public void AddsTheBadgesAndTheDamageLineAtTheEnd()
    {
        CardDisplay display = Layout(Model with { SkidPlates = true, WaterResistant = true, DamagePercent = 25 });
        AssertRect(new CardRect(22, 438, 130, 29), Element(display, "Badge.SkidPlates").Rect);
        AssertRect(new CardRect(162, 438, 170, 29), Element(display, "Badge.WaterResistant").Rect);
        var damage = (CardText)Element(display, "Damage");
        AssertRect(new CardRect(22, 474.2, 541, 28), damage.Rect);
        Assert.Equal("Damage: −25% torque", damage.Text);
        Assert.Equal(CardColors.LossFill, damage.Color);
        Assert.Equal(524.2, display.Height, Precision);
    }

    [Fact]
    public void ShowsOnlyTheBadgesTheCarHas()
    {
        CardDisplay display = Layout(Model with { WaterResistant = true });
        Assert.Equal(22, Element(display, "Badge.WaterResistant").Rect.X);
        Assert.DoesNotContain(display.Elements, element => element.Name.StartsWith("Badge.SkidPlates", System.StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(300, 489, 1)]
    [InlineData(600, 489, 0.815)]
    [InlineData(1000, 489, 0.78)]
    public void ScalesTheRowsDownWhenTheyDoNotFit(double need, double room, double expected)
    {
        Assert.Equal(expected, CardLayout.FitScale(need, room), Precision);
    }

    [Fact]
    public void CapsTheCardHeightAndSqueezesTheRows()
    {
        var rows = Enumerable.Range(0, 20).Select(index => new DataRow($"R{index}", "Row", "1")).ToList();
        CardDisplay display = Layout(Model with { Rows = rows });
        Assert.Equal(CardMetrics.MaxHeight, display.Height);
        Assert.Equal(28 * 0.78, Element(display, "Row.R0.Name").Rect.Height, Precision);
    }

    [Fact]
    public void BuildsTheModelOfACar()
    {
        CardModel model = CardModels.Of(CardTestCars.Car, new StatScale(), new DisplayFormat(Units.Metric, CardTexts.English), "Test (stock)", 12, previewPossible: true, preview: null, effectUnknown: false);
        Assert.Equal("Test (stock)", model.CarName);
        Assert.Equal(1000, model.PerformanceIndex); // every range empty puts every bar at 100
        Assert.Equal('S', model.ClassLetter);
        Assert.Equal(["TopSpeed", "Acceleration", "Climbing", "Handling", "Offroad"], model.Bars.Select(bar => bar.Key));
        Assert.All(model.Bars, bar => Assert.Equal(100, bar.Value));
        Assert.Equal(
            new Dictionary<string, string>
            {
                ["Power"] = "178 PS", ["Torque"] = "300 Nm", ["Weight"] = "2000 kg",
                ["Drivetrain"] = "4x4 part-time + low range", ["Gears"] = "3", ["Tires"] = "31.5″ (80 cm)",
            },
            model.Rows.ToDictionary(row => row.Label, row => row.Value));
        Assert.Equal(12, model.DamagePercent);
        Assert.True(model.PreviewPossible);
        Assert.True(model.SkidPlates);
        Assert.False(model.WaterResistant);
    }

    // At fs = 20 with a preview possible: change column 503..563, value 453..497, track 192 wide 253.
    [Fact]
    public void DrawsABarsGainAndTheValueAfterThePart()
    {
        CardDisplay display = Layout(Model with { PreviewPossible = true, Bars = [new("TopSpeed", "Top Speed", 50, 70)] });
        AssertRect(new CardRect(192, 0, 126.5, 0), Element(display, "Bar.TopSpeed.Fill").Rect with { Y = 0, Height = 0 });
        var segment = (CardBox)Element(display, "Bar.TopSpeed.Preview");
        AssertRect(new CardRect(318.5, 0, 50.6, 0), segment.Rect with { Y = 0, Height = 0 });
        Assert.Equal(CardColors.GainFill, segment.Color);
        var change = (CardText)Element(display, "Bar.TopSpeed.Change");
        Assert.Equal(("\u2192 70", CardColors.GainText, 503.0, 60.0), (change.Text, change.Color, change.Rect.X, change.Rect.Width));
    }

    [Fact]
    public void DrawsABarsLossFromThePreview()
    {
        CardDisplay display = Layout(Model with { PreviewPossible = true, Bars = [new("TopSpeed", "Top Speed", 50, 49)] });
        Assert.Equal(123.97, Element(display, "Bar.TopSpeed.Fill").Rect.Width, Precision);
        var segment = (CardBox)Element(display, "Bar.TopSpeed.Preview");
        Assert.Equal(2.53, segment.Rect.Width, Precision); // one point of 253
        Assert.Equal(CardColors.LossFill, segment.Color);
        Assert.Equal("\u2192 49", ((CardText)Element(display, "Bar.TopSpeed.Change")).Text);
    }

    [Fact]
    public void DrawsNoChangeWithoutAPreview()
    {
        CardDisplay display = Layout(Model with { PreviewPossible = true });
        Assert.DoesNotContain(display.Elements, element => element.Name.EndsWith(".Change", System.StringComparison.Ordinal) || element.Name.EndsWith(".Preview", System.StringComparison.Ordinal));
        Assert.DoesNotContain(display.Elements, element => element.Name is "Header.PI.Preview" or "Header.PI.Arrow" or "Notice.EffectUnknown");
    }

    [Fact]
    public void ShowsARowsPreviewInItsTone()
    {
        CardDisplay display = Layout(Model with { Rows = [new("Power", "Power", "178 PS", "200 PS", RowTone.Gain), new("Gears", "Gears", "3", "4")] });
        Assert.Equal("178 PS \u2192 <#8BE083>200 PS</color>", ((CardText)Element(display, "Row.Power.Value")).Text);
        Assert.Equal("3 \u2192 <#F2CF3C>4</color>", ((CardText)Element(display, "Row.Gears.Value")).Text);
    }

    // The index after the part takes the PI column, its class badge 449..487; the arrow is 32 wide before them, then the
    // current index 349..417 and its badge 303..341.
    [Fact]
    public void ShowsTheIndexAndTheClassBeforeAndAfterThePart()
    {
        CardDisplay display = Layout(Model with { PreviewPerformanceIndex = 590, PreviewClassLetter = 'B' });
        Assert.Equal(("512", Primary), Shown(display, "Header.PI"));
        Assert.Equal("C", Shown(display, "Header.Class.Letter").Text);
        Assert.Equal(("590", CardColors.GainText), Shown(display, "Header.PI.Preview"));
        Assert.Equal("B", Shown(display, "Header.Class.Preview.Letter").Text);
        Assert.Equal("\u2192", Shown(display, "Header.PI.Arrow").Text);
        AssertRect(new CardRect(495, 30.5, 68, 38), Element(display, "Header.PI.Preview").Rect);
        AssertRect(new CardRect(449, 30.5, 38, 38), Element(display, "Header.Class.Preview").Rect);
        AssertRect(new CardRect(417, 30.5, 32, 38), Element(display, "Header.PI.Arrow").Rect);
        AssertRect(new CardRect(349, 30.5, 68, 38), Element(display, "Header.PI").Rect);
        AssertRect(new CardRect(303, 30.5, 38, 38), Element(display, "Header.Class").Rect);
        Assert.Equal(303 - 34, Element(display, "Header.Name").Rect.Width, Precision);
    }

    [Fact]
    public void ShowsOneClassWhenThePartKeepsIt()
    {
        CardDisplay display = Layout(Model with { PreviewPerformanceIndex = 505, PreviewClassLetter = 'C' });
        Assert.Equal(("505", CardColors.LossText), Shown(display, "Header.PI.Preview"));
        Assert.DoesNotContain(display.Elements, element => element.Name == "Header.Class.Preview");
        AssertRect(new CardRect(463, 30.5, 32 + 68 - 30, 38), Element(display, "Header.PI.Arrow").Rect); // up to the 30 wide number
        AssertRect(new CardRect(349, 30.5, 38, 38), Element(display, "Header.Class").Rect);
    }

    [Fact]
    public void SaysWhenThePartsEffectIsUnknown()
    {
        CardDisplay display = Layout(Model with { EffectUnknown = true });
        var notice = (CardText)Element(display, "Notice.EffectUnknown");
        Assert.Equal(("effect unknown", CardColors.Accent), (notice.Text, notice.Color));
        Assert.Equal(Element(display, "Row.Tires.Name").Rect.Bottom + 0.6 * 12, notice.Rect.Y, Precision);
    }
}
