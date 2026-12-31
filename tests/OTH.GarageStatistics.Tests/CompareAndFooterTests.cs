using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>
/// The comparison (spec 4.6, 4.7) and the footer (4.10) at fs = 20: PI column 495..563, badge 449..487, header bottom
/// 77, so the comparison row sits at 89, 28 high, and the bars start under it at 117. A fake font gives 10 units per
/// character.
/// </summary>
public class CompareAndFooterTests
{
    private const double Precision = 1e-9;

    private static readonly Rgba Primary = new(0.9, 0.9, 0.9);

    private static readonly CardModel Model = new()
    {
        CarName = "Le Brick",
        PerformanceIndex = 512,
        ClassLetter = 'C',
        Bars = [new("TopSpeed", "Top Speed", 50, Compare: 40), new("Acceleration", "Acceleration", 30, Compare: 30)],
        Rows = [new("Power", "Power", "178 PS", Compare: "120 PS"), new("Gears", "Gears", "3", Compare: "3")],
        Compare = new CompareCar("Le Bull (stock)", 470, 'D'),
    };

    private static readonly FooterHint[] KeyboardHints =
    [
        new("Tabs", [new KeyCap("1"), new KeyCap("2")], "Tabs"),
        new("Compare", [new KeyCap("C")], "Compare"),
    ];

    private static double Measure(string text, TextStyle style) => 10 * text.Length;

    private static CardDisplay Layout(CardModel model) => CardLayout.Build(model, CardMetrics.For(20), Primary, Measure);

    private static CardElement Element(CardDisplay display, string name) => Assert.Single(display.Elements, element => element.Name == name);

    private static bool Has(CardDisplay display, string name) => display.Elements.Any(element => element.Name == name);

    private static void AssertRect(CardRect expected, CardRect actual)
    {
        Assert.Equal(expected.X, actual.X, Precision);
        Assert.Equal(expected.Y, actual.Y, Precision);
        Assert.Equal(expected.Width, actual.Width, Precision);
        Assert.Equal(expected.Height, actual.Height, Precision);
    }

    [Fact]
    public void PlacesTheComparisonRowUnderTheHeader()
    {
        CardDisplay display = Layout(Model);

        var name = (CardText)Element(display, "Compare.Name");
        Assert.Equal(("vs Le Bull (stock)", CardColors.CompareText), (name.Text, name.Color));
        AssertRect(new CardRect(22, 89, 415, 28), name.Rect);
        AssertRect(new CardRect(456, 91, 24, 24), Element(display, "Compare.Class").Rect); // min(28, 24), centered under the badge
        Assert.Equal(CardColors.CompareFill, ((CardBox)Element(display, "Compare.Class")).Color);
        Assert.Equal(("D", CardColors.Ink), (((CardText)Element(display, "Compare.Class.Letter")).Text, ((CardText)Element(display, "Compare.Class.Letter")).Color));
        var index = (CardText)Element(display, "Compare.PI");
        Assert.Equal(("470", CardColors.CompareText, TextAlign.Right), (index.Text, index.Color, index.Align));
        AssertRect(new CardRect(495, 89, 68, 28), index.Rect);
        Assert.Equal(117, Element(display, "Bar.TopSpeed.Name").Rect.Y, Precision);
    }

    // Comparing: compare column 519..563, value 469..513, track 192 wide 269.
    [Fact]
    public void DrawsTheComparedValueAndItsMarkerOnEachBar()
    {
        CardDisplay display = Layout(Model);

        AssertRect(new CardRect(469, 117, 44, 31), Element(display, "Bar.TopSpeed.Value").Rect);
        var compared = (CardText)Element(display, "Bar.TopSpeed.Compare");
        Assert.Equal(("40", CardColors.CompareText), (compared.Text, compared.Color));
        AssertRect(new CardRect(519, 117, 44, 31), compared.Rect);
        Assert.Equal(269, Element(display, "Bar.TopSpeed.Track").Rect.Width, Precision);
        var marker = (CardBox)Element(display, "Bar.TopSpeed.Marker");
        AssertRect(new CardRect(299.6 - 1.7, 123.5, 3.4, 18), marker.Rect); // 192 + 0.4 × 269, max(3, 0.17 fs) wide, track + 8 high
        Assert.Equal(CardColors.CompareFill, marker.Color);
        Assert.Equal("30", ((CardText)Element(display, "Bar.Acceleration.Compare")).Text); // the same value shows too
        Assert.True(Has(display, "Bar.Acceleration.Marker"));
    }

    [Fact]
    public void KeepsTheChangeColumnBetweenTheValueAndTheComparison()
    {
        CardModel model = Model with { PreviewPossible = true, Bars = [new("TopSpeed", "Top Speed", 50, 60, 40)] };

        CardDisplay display = Layout(model);

        Assert.Equal(519, Element(display, "Bar.TopSpeed.Compare").Rect.X, Precision);
        AssertRect(new CardRect(453, 117, 60, 31), Element(display, "Bar.TopSpeed.Change").Rect);
        Assert.Equal(403, Element(display, "Bar.TopSpeed.Value").Rect.X, Precision);
    }

    // Bars end at 117 + 2 × 31 = 179, the divider at 187.4, the rows from 197.8. Name 135, value 233, a gap of 20.
    [Fact]
    public void NarrowsTheDataRowsForTheComparedColumn()
    {
        CardDisplay display = Layout(Model);

        AssertRect(new CardRect(22, 197.8, 135, 28), Element(display, "Row.Power.Name").Rect);
        AssertRect(new CardRect(157, 197.8, 233, 28), Element(display, "Row.Power.Value").Rect);
        var compared = (CardText)Element(display, "Row.Power.Compare");
        Assert.Equal(("120 PS", CardColors.CompareText, true), (compared.Text, compared.Color, compared.AutoShrink));
        AssertRect(new CardRect(410, 197.8, 153, 28), compared.Rect);
        Assert.Equal("3", ((CardText)Element(display, "Row.Gears.Compare")).Text);
    }

    [Fact]
    public void SaysThatTheShownCarIsTheComparedOneInPlaceOfAComparisonWithItself()
    {
        CardModel model = Model with { Compare = null, IsComparedCar = true, Bars = [new("TopSpeed", "Top Speed", 50)] };

        CardDisplay display = Layout(model);

        var row = (CardText)Element(display, "Compare.Self");
        Assert.Equal(("Pinned for comparison", CardColors.CompareText), (row.Text, row.Color));
        AssertRect(new CardRect(22, 89, 541, 28), row.Rect);
        Assert.False(Has(display, "Compare.Name"));
        Assert.Equal(117, Element(display, "Bar.TopSpeed.Name").Rect.Y, Precision);
        Assert.Equal(206, Element(display, "Row.Power.Name").Rect.Width, Precision);
    }

    [Fact]
    public void DrawsNoComparisonWhenNotComparing()
    {
        CardModel model = Model with
        {
            Compare = null,
            Bars = [new("TopSpeed", "Top Speed", 50)],
            Rows = [new("Power", "Power", "178 PS")],
        };

        CardDisplay display = Layout(model);

        Assert.DoesNotContain(display.Elements, element => element.Name.StartsWith("Compare.", System.StringComparison.Ordinal) || element.Name.EndsWith(".Compare", System.StringComparison.Ordinal) || element.Name.EndsWith(".Marker", System.StringComparison.Ordinal));
        Assert.Equal(89, Element(display, "Bar.TopSpeed.Name").Rect.Y, Precision);
        Assert.Equal(206, Element(display, "Row.Power.Name").Rect.Width, Precision);
    }

    [Fact]
    public void TheDrivingTabShowsTheComparisonAndItsOwnBodyInPlaceOfThePerformanceOne()
    {
        CardModel model = Model with { Tab = CardTab.Driving, Hints = KeyboardHints, Driving = new DrivingModel { Rows = [new("Winch", "Winch", "—")] } };

        CardDisplay display = Layout(model);

        Assert.Equal(CardColors.Accent, ((CardBox)Element(display, "Tab.Driving")).Color);
        Assert.True(Has(display, "Compare.Name"));
        Assert.False(Has(display, "Bar.TopSpeed.Name"));
        Assert.False(Has(display, "Row.Power.Name"));
        Assert.Equal(Element(display, "Driving.Winch.Name").Rect.Bottom + 6, Element(display, "Footer.Divider").Rect.Y, Precision);
    }

    // An empty Performance body is its divider and gaps, 18.8: row at 121.8 under a divider at 113.8; caps 25 wide (at least
    // the row), "/" with 3 each side, labels 6 after the caps.
    [Fact]
    public void LaysTheHintsOutLeftToRight()
    {
        CardDisplay display = Layout(Model with { Compare = null, Bars = [], Rows = [], Hints = KeyboardHints });

        AssertRect(new CardRect(22, 113.8, 541, 2), Element(display, "Footer.Divider").Rect);
        AssertRect(new CardRect(22, 121.8, 25, 25), Element(display, "Footer.Tabs.Cap0").Rect);
        Assert.Equal(CardColors.KeyCap, ((CardBox)Element(display, "Footer.Tabs.Cap0")).Color);
        Assert.Equal("1", ((CardText)Element(display, "Footer.Tabs.Cap0.Label")).Text);
        AssertRect(new CardRect(50, 121.8, 10, 25), Element(display, "Footer.Tabs.Slash1").Rect);
        Assert.Equal(63, Element(display, "Footer.Tabs.Cap1").Rect.X, Precision);
        var label = (CardText)Element(display, "Footer.Tabs.Label");
        Assert.Equal(("Tabs", Primary, 16.0), (label.Text, label.Color, label.Style.Size));
        AssertRect(new CardRect(94, 121.8, 40, 25), label.Rect);
        var separator = (CardText)Element(display, "Footer.Separator1");
        Assert.Equal(("·", CardColors.Dim(Primary)), (separator.Text, separator.Color));
        Assert.Equal(140, separator.Rect.X, Precision);
        Assert.Equal(156, Element(display, "Footer.Compare.Cap0").Rect.X, Precision);
        Assert.Equal(187, Element(display, "Footer.Compare.Label").Rect.X, Precision);
        Assert.Equal(168.8, display.Height, Precision);
    }

    [Fact]
    public void StartsAHeldHintWithHoldAndWidensAWideCap()
    {
        FooterHint[] hints = [new("CompareOff", [new KeyCap("View", "SelectButton", 3)], "Off", Held: true), new("Wide", [new KeyCap("Backspace")], "x")];

        CardDisplay display = Layout(Model with { Compare = null, Bars = [], Rows = [], Hints = hints });

        var hold = (CardText)Element(display, "Footer.CompareOff.Hold");
        Assert.Equal(("hold", CardColors.Dim(Primary), 22.0), (hold.Text, hold.Color, hold.Rect.X));
        var icon = (CardIcon)Element(display, "Footer.CompareOff.Cap0");
        Assert.Equal("SelectButton", icon.Icon);
        AssertRect(new CardRect(68, 121.8, 60, 25), icon.Rect); // the aspect clamped to 2.4
        Assert.Equal(104, Element(display, "Footer.Wide.Cap0").Rect.Width, Precision); // 90 + 0.7 fs
    }

    [Fact]
    public void ShrinksARowWiderThanTheCardAsAWhole()
    {
        FooterHint[] hints = [new("Long", [new KeyCap("C")], new string('x', 60))];
        double scale = 541.0 / 631; // 25 + 6 + 600

        CardDisplay display = Layout(Model with { Compare = null, Bars = [], Rows = [], Hints = hints });

        var label = (CardText)Element(display, "Footer.Long.Label");
        AssertRect(new CardRect(22 + 31 * scale, 121.8 + (25 - 25 * scale) / 2, 600 * scale, 25 * scale), label.Rect);
        Assert.Equal(16 * scale, label.Style.Size, Precision);
        Assert.Equal(563, label.Rect.X + label.Rect.Width, Precision);
    }

    [Fact]
    public void TheFooterFollowsThePerformanceTab()
    {
        CardModel model = Model with { Compare = null, Bars = [new("TopSpeed", "Top Speed", 50)], Rows = [new("Power", "Power", "178 PS")], Hints = KeyboardHints };

        CardDisplay display = Layout(model);

        double rowsBottom = Element(display, "Row.Power.Name").Rect.Bottom;
        Assert.Equal(rowsBottom + 6, Element(display, "Footer.Divider").Rect.Y, Precision);
        Assert.Equal(rowsBottom + 6 + 2 + 6, Element(display, "Footer.Tabs.Cap0").Rect.Y, Precision);
    }

    [Fact]
    public void TheFooterTakesItsRoomFromTheRows()
    {
        var rows = Enumerable.Range(0, 12).Select(index => new DataRow($"R{index}", "Row", "1")).ToList();
        CardModel model = Model with { Compare = null, Rows = rows, Bars = [.. Enumerable.Range(0, 5).Select(index => new BarRow($"B{index}", "Bar", 50))] };

        double without = Element(Layout(model), "Row.R0.Name").Rect.Height;
        double with = Element(Layout(model with { Hints = KeyboardHints }), "Row.R0.Name").Rect.Height;

        // need 155 + 16.8 + 2 + 336 = 509.8; room 489, then 489 − 39 with the footer
        Assert.Equal(28 * 489 / 509.8, without, Precision);
        Assert.Equal(28 * 450 / 509.8, with, Precision);
    }

    [Fact]
    public void TheModelComparesWithAnotherCar()
    {
        CarSpec car = CardTestCars.Car;
        var scale = new StatScale { PowerToWeight = new StatRange(0, 200) };

        CardModel model = CardModels.Of(
            car, scale, new DisplayFormat(Units.Metric, CardTexts.English), "Test", null, false, null, false, (car with { MassKg = 4000 }, "Heavy"));

        BarRow acceleration = Assert.Single(model.Bars, bar => bar.Key == "Acceleration");
        Assert.Equal((33, 16), (acceleration.Value, acceleration.Compare!.Value)); // 65.5 then 32.75 kW/t
        Assert.Equal(100, Assert.Single(model.Bars, bar => bar.Key == "Climbing").Compare);
        Assert.Equal("4000 kg", Assert.Single(model.Rows, row => row.Key == "Weight").Compare);
        DataRow power = Assert.Single(model.Rows, row => row.Key == "Power");
        Assert.Equal(power.Value, power.Compare);
        DataRow drivetrain = Assert.Single(model.Rows, row => row.Key == "Drivetrain");
        Assert.Equal(("4x4 PT + low", "4x4 PT + low"), (drivetrain.Value, drivetrain.Compare));
        Assert.Equal("Heavy", model.Compare!.Name);
        Assert.Equal(model.PerformanceIndex - 38, model.Compare.PerformanceIndex); // 9 × 0.25 × (33 − 16)
    }

    [Fact]
    public void ThePreviewKeepsTheComparisonAndItsShortForm()
    {
        CarSpec car = CardTestCars.Car;
        CardModel model = CardModels.Of(
            car, new StatScale(), new DisplayFormat(Units.Metric, CardTexts.English), "Test", null, true, car with { Drive = DriveKind.FourWheelFullTime }, false,
            (car with { MassKg = 4000 }, "Heavy"));

        DataRow drivetrain = Assert.Single(model.Rows, row => row.Key == "Drivetrain");
        Assert.Equal(("4x4 PT + low", "4x4 FT + low"), (drivetrain.Value, drivetrain.Preview));
        Assert.Equal("4000 kg", Assert.Single(model.Rows, row => row.Key == "Weight").Compare);
    }
}
