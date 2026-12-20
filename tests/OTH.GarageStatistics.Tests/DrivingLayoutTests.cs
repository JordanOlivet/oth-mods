using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>
/// The Driving tab's body at fs = 20 (spec 4.8): rows 24 high, headings 19, chips 24, the schematic 110; the body starts
/// at 89, under the header. A fake font gives 10 units per character, so a chip "1L 19" is 50 + 16 wide.
/// </summary>
public class DrivingLayoutTests
{
    private const double Precision = 1e-9;

    private static readonly Rgba Primary = new(0.9, 0.9, 0.9);

    private static readonly DrivingModel Driving = new()
    {
        TipRows = [new("TipSide", "Side", "45°"), new("TipUphill", "Uphill", "51°"), new("TipDownhill", "Downhill", "62°")],
        GearHeading = "MAX SPEED PER GEAR (km/h)",
        Gears = [.. Enumerable.Range(1, 8).Select(gear => new GearChip($"{gear}L", "19"))],
        Rows =
        [
            new("GroundClearance", "Ground clearance", "25 cm"), new("Tires", "Tires", "31.5″ (80 cm)"), new("Drivetrain", "Drivetrain", "4x2"),
            new("CenterDiff", "Center diff", "—"), new("InterAxleDiff", "Inter-axle diff", "—"), new("TurningRadius", "Turning radius", "5.1 m"),
            new("Winch", "Winch", "—"),
        ],
    };

    private static readonly CardModel Model = new()
    {
        CarName = "Le Brick",
        PerformanceIndex = 512,
        ClassLetter = 'C',
        Tab = CardTab.Driving,
        Driving = Driving,
    };

    private static double Measure(string text, TextStyle style) => 10 * text.Length;

    private static CardDisplay Layout(CardModel model, bool schematic = true) =>
        CardLayout.Build(model, CardMetrics.For(20), Primary, Measure, schematic);

    private static T Element<T>(CardDisplay display, string name)
        where T : CardElement => Assert.IsType<T>(Assert.Single(display.Elements, element => element.Name == name));

    private static void AssertRect(CardRect expected, CardRect actual)
    {
        Assert.Equal(expected.X, actual.X, Precision);
        Assert.Equal(expected.Y, actual.Y, Precision);
        Assert.Equal(expected.Width, actual.Width, Precision);
        Assert.Equal(expected.Height, actual.Height, Precision);
    }

    [Fact]
    public void ShowsTheSchematicThenTheTipOverAnglesUnderTheHeader()
    {
        CardDisplay display = Layout(Model);
        Assert.DoesNotContain(display.Elements, element => element.Name.StartsWith("Bar.", System.StringComparison.Ordinal));
        Assert.Equal(89 + 110 - 6 - 1, Element<CardBox>(display, "Schematic.Ground").Rect.Y, Precision);
        CardText heading = Element<CardText>(display, "Driving.Heading.Tip");
        Assert.Equal("TIP-OVER ANGLES (STATIC)", heading.Text);
        AssertRect(new CardRect(22, 206.2, 541, 19), heading.Rect);
        Assert.Equal(new TextStyle(CardFont.Body, 0.78 * 20, 3), heading.Style);
        Assert.Equal(CardColors.Dim(Primary), heading.Color);
        AssertRect(new CardRect(22, 225.2, 184, 24), Element<CardText>(display, "Driving.TipSide.Name").Rect);
        CardText value = Element<CardText>(display, "Driving.TipDownhill.Value");
        Assert.Equal("62°", value.Text);
        AssertRect(new CardRect(206, 273.2, 357, 24), value.Rect);
    }

    [Fact]
    public void WrapsTheGearChipsUnderTheirHeading()
    {
        CardDisplay display = Layout(Model);
        AssertRect(new CardRect(22, 305.6, 541, 2), Element<CardBox>(display, "Divider.Driving.Gears").Rect);
        Assert.Equal(316, Element<CardText>(display, "Driving.Heading.Gears").Rect.Y, Precision);
        AssertRect(new CardRect(22, 335, 66, 24), Element<CardBox>(display, "Driving.Gear.1L").Rect);
        AssertRect(new CardRect(22 + 6 * 74, 335, 66, 24), Element<CardBox>(display, "Driving.Gear.7L").Rect);
        AssertRect(new CardRect(22, 365, 66, 24), Element<CardBox>(display, "Driving.Gear.8L").Rect);
        CardText label = Element<CardText>(display, "Driving.Gear.1L.Label");
        Assert.Equal(("1L 19", TextAlign.Center, true), (label.Text, label.Align, label.Rich));
        Assert.Equal(CardColors.Pill, Element<CardBox>(display, "Driving.Gear.1L").Color);
    }

    [Fact]
    public void EndsWithTheDrivingRowsUnderADivider()
    {
        CardDisplay display = Layout(Model);
        Assert.Equal(397.4, Element<CardBox>(display, "Divider.Driving.Rows").Rect.Y, Precision);
        AssertRect(new CardRect(22, 407.8, 184, 24), Element<CardText>(display, "Driving.GroundClearance.Name").Rect);
        Assert.Equal(407.8 + 6 * 24, Element<CardText>(display, "Driving.Winch.Value").Rect.Y, Precision);
        Assert.Equal(407.8 + 7 * 24 + 22, display.Height, Precision);
    }

    [Fact]
    public void ChipTextsCarryThePreviewAndTheComparedSpeed()
    {
        Assert.Equal("2H 31 → <#F2CF3C>35</color>", DrivingLayout.ChipText(new GearChip("2H", "31", Preview: "35")));
        Assert.Equal("2H 31 · <#8CC5FF>28</color>", DrivingLayout.ChipText(new GearChip("2H", "31", Compare: "28")));
    }

    [Fact]
    public void NarrowsTheRowsAndAddsTheComparedColumnWhileComparing()
    {
        CardModel model = Model with
        {
            Compare = new CompareCar("Le Boar", 598, 'B'),
            Driving = Driving with { Rows = [new("Drivetrain", "Drivetrain", "4x4 PT", Compare: "4x2")] },
        };
        CardDisplay display = Layout(model);
        double y = Element<CardText>(display, "Driving.Drivetrain.Name").Rect.Y;
        double height = Element<CardText>(display, "Driving.Drivetrain.Name").Rect.Height;
        AssertRect(new CardRect(22, y, 146, height), Element<CardText>(display, "Driving.Drivetrain.Name").Rect);
        AssertRect(new CardRect(168, y, 227, height), Element<CardText>(display, "Driving.Drivetrain.Value").Rect);
        CardText compared = Element<CardText>(display, "Driving.Drivetrain.Compare");
        Assert.Equal(("4x2", CardColors.CompareText), (compared.Text, compared.Color));
        AssertRect(new CardRect(415, y, 148, height), compared.Rect);
    }

    [Fact]
    public void ShowsTheEffectUnknownNoticeAboveTheSchematic()
    {
        CardDisplay display = Layout(Model with { EffectUnknown = true });
        CardText notice = Element<CardText>(display, "Notice.EffectUnknown");
        Assert.Equal(("effect unknown", 89.0, CardColors.Accent), (notice.Text, notice.Rect.Y, notice.Color));
        Assert.Equal(notice.Rect.Bottom + 110 - 7, Element<CardBox>(display, "Schematic.Ground").Rect.Y, Precision);
    }

    [Fact]
    public void GoesOnWithoutTheSchematicOnceItCouldNotBeDrawn()
    {
        CardDisplay display = Layout(Model, schematic: false);
        Assert.DoesNotContain(display.Elements, element => element.Name.StartsWith("Schematic.", System.StringComparison.Ordinal));
        Assert.Equal(89, Element<CardText>(display, "Driving.Heading.Tip").Rect.Y, Precision);
    }

    [Fact]
    public void ScalesTheRowsIntoTheRoomTheSchematicAndTheFooterLeave()
    {
        // Need 404.8 (the comparison row, 10 rows, 2 headings, 2 chip lines, 2 dividers and their gaps); room 600 − 111 − 39 − 110 = 340.
        CardModel model = Model with
        {
            Compare = new CompareCar("Le Boar", 598, 'B'),
            Hints = [new FooterHint("Tabs", [new KeyCap("1")], "Tabs")],
        };
        CardDisplay display = Layout(model);
        double scale = 340 / 404.8;
        Assert.Equal(24 * scale, Element<CardText>(display, "Driving.TipSide.Name").Rect.Height, Precision);
        Assert.Equal(89 + 28 * scale + 110 - 7, Element<CardBox>(display, "Schematic.Ground").Rect.Y, Precision);
        Assert.Equal(600, display.Height, 1e-6);
    }
}
