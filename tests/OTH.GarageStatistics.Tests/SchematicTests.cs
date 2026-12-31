using System.Collections.Generic;
using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>
/// The side view (spec 4.8) in an area 541 × 110 at (22, 100), fs = 20. For the test car (wheelbase 2.5, wheel radius 0.4,
/// CoG 0.8 high and 1 ahead of the rear axle) the belt is at 2.9 r = 1.16 and the cab's top at 1.68: the height sets the
/// scale, 100 / 1.68 units a metre, the ground is at 204 and the cab's top at 104.
/// </summary>
public class SchematicTests
{
    private const double Precision = 1e-9;
    private const double Scale = 100 / 1.68;
    private const double GroundY = 204;

    private static readonly CardRect Area = new(22, 100, 541, 110);
    private static readonly Rgba Primary = new(0.9, 0.9, 0.9);

    private static readonly SchematicModel Car = new()
    {
        WheelbaseM = 2.5,
        WheelRadiusM = 0.4,
        CogHeightM = 0.8,
        CogToRearAxleM = 1.0,
        HeightText = "80 cm",
        WeightSplit = "F 40% / R 60%",
    };

    private static List<CardElement> Place(SchematicModel model)
    {
        var elements = new List<CardElement>();
        SchematicLayout.Place(model, CardTexts.English, Area, CardMetrics.For(20), Primary, elements);
        return elements;
    }

    private static T Element<T>(List<CardElement> elements, string name)
        where T : CardElement => Assert.IsType<T>(Assert.Single(elements, element => element.Name == name));

    private static double CenterX(CardRect rect) => rect.X + rect.Width / 2;

    private static double CenterY(CardRect rect) => rect.Y + rect.Height / 2;

    [Fact]
    public void ScalesTheCarToTheAreaAndCentersIt()
    {
        List<CardElement> elements = Place(Car);
        CardShape body = Element<CardShape>(elements, "Schematic.Body");
        Assert.Equal(DrawnSprite.Body, body.Sprite);
        Assert.Equal(Rgba.White(0.55), body.Tint);
        Assert.Equal(22 + 541 / 2.0, CenterX(body.Rect), Precision);
        Assert.Equal(1.58 * 2.5 * Scale, body.Rect.Width, Precision);
        Assert.Equal(GroundY - 1.16 * Scale, body.Rect.Y, Precision);
        Assert.Equal(GroundY - 0.44 * Scale, body.Rect.Bottom, Precision);
        CardShape cab = Element<CardShape>(elements, "Schematic.Cab");
        Assert.Equal(104, cab.Rect.Y, Precision);
        Assert.Equal(body.Rect.Y, cab.Rect.Bottom, Precision);
        Assert.Equal(new CardRect(26, GroundY - 1, 533, 2), Element<CardBox>(elements, "Schematic.Ground").Rect);
    }

    [Fact]
    public void PutsTheWheelsOnTheGroundAtBothAxlesAndTheCabOverThem()
    {
        List<CardElement> elements = Place(Car);
        CardRect rear = Element<CardShape>(elements, "Schematic.Wheel.Rear").Rect;
        CardRect front = Element<CardShape>(elements, "Schematic.Wheel.Front").Rect;
        CardRect body = Element<CardShape>(elements, "Schematic.Body").Rect;
        CardRect cab = Element<CardShape>(elements, "Schematic.Cab").Rect;
        Assert.Equal((GroundY, GroundY), (rear.Bottom, front.Bottom));
        Assert.Equal(0.8 * Scale, rear.Width, Precision);
        Assert.Equal(2.5 * Scale, CenterX(front) - CenterX(rear), Precision);
        Assert.Equal(body.X + 0.28 * 2.5 * Scale, CenterX(rear), Precision);
        Assert.Equal(CenterX(rear) + 0.1 * 2.5 * Scale, cab.X, Precision);
        Assert.Equal(0.78 * 2.5 * Scale, cab.Width, Precision);
    }

    [Fact]
    public void DropsADashedLineFromTheCogSymbolToTheGround()
    {
        List<CardElement> elements = Place(Car);
        CardShape cog = Element<CardShape>(elements, "Schematic.Cog");
        CardRect rear = Element<CardShape>(elements, "Schematic.Wheel.Rear").Rect;
        Assert.Equal(new CardRect(CenterX(rear) + 1.0 * Scale - 10, GroundY - 0.8 * Scale - 10, 20, 20), cog.Rect);
        Assert.Equal(Rgba.White(1), cog.Tint);
        CardBox[] dashes = [.. elements.OfType<CardBox>().Where(box => box.Name.StartsWith("Schematic.Dash.", System.StringComparison.Ordinal))];
        Assert.Equal(6, dashes.Length);
        Assert.Equal(new CardRect(CenterX(cog.Rect) - 1, cog.Rect.Bottom, 2, 4), dashes[0].Rect);
        Assert.Equal(cog.Rect.Bottom + 7, dashes[1].Rect.Y, Precision);
        Assert.Equal(GroundY, dashes[^1].Rect.Bottom, Precision);
        Assert.Equal(Rgba.White(0.9), dashes[0].Color);
    }

    [Fact]
    public void WritesTheSplitAndTheHeightAtTheTopLeftAndTheFrontAtTheTopRight()
    {
        List<CardElement> elements = Place(Car);
        CardShape symbol = Element<CardShape>(elements, "Schematic.Height.Symbol");
        Assert.Equal((DrawnSprite.Cog, new CardRect(22, 126, 20, 20)), (symbol.Sprite, symbol.Rect));
        CardText height = Element<CardText>(elements, "Schematic.Height");
        Assert.Equal("80 cm", height.Text);
        Assert.Equal(new CardRect(48, 124, 144, 24), height.Rect);
        Assert.Equal(new TextStyle(CardFont.Body, 17), height.Style);
        CardText split = Element<CardText>(elements, "Schematic.WeightSplit");
        Assert.Equal(("F 40% / R 60%", new CardRect(22, 100, 170, 24)), (split.Text, split.Rect));
        CardText front = Element<CardText>(elements, "Schematic.Front");
        Assert.Equal(("FRONT →", new CardRect(451, 100, 110, 24), TextAlign.Right), (front.Text, front.Rect, front.Align));
    }

    // An icon 100 x 60 whose car fills 10..90 and 5..45, its axles at 26 and 74: 48 pixels for 2.5 m. The car is 4.17 m long
    // and 2.08 m high, so the area's height sets the scale, 100 units for its 40 pixels.
    [Fact]
    public void StandsTheCarsIconOnTheGroundWithItsWheelsAWheelbaseApart()
    {
        List<CardElement> elements = Place(Car with { CarId = "Car_A", Silhouette = new Silhouette(100, 60, 10, 90, 5, 45, 26, 74) });

        CardCar car = Element<CardCar>(elements, "Schematic.Car");
        Assert.Equal("Car_A", car.CarId);
        Assert.Equal((250.0, 150.0), (car.Rect.Width, car.Rect.Height));
        Assert.Equal(GroundY + 5 * 2.5, car.Rect.Bottom, Precision);
        Assert.Equal(22 + 541 / 2.0, car.Rect.X + 50 * 2.5, Precision);
        double metre = 48 * 2.5 / 2.5;
        CardRect cog = Element<CardShape>(elements, "Schematic.Cog").Rect;
        Assert.Equal(car.Rect.X + 26 * 2.5 + 1.0 * metre, CenterX(cog), Precision);
        Assert.Equal(GroundY - 0.8 * metre, CenterY(cog), Precision);
        Assert.DoesNotContain(elements, element => element.Name is "Schematic.Body" or "Schematic.Cab" or "Schematic.Wheel.Rear");
    }

    [Fact]
    public void KeepsALongCarsIconClearOfTheTexts()
    {
        CardCar car = Element<CardCar>(Place(Car with { Silhouette = new Silhouette(100, 60, 0, 100, 0, 20, 26, 74) }), "Schematic.Car");
        Assert.Equal(22 + 150, car.Rect.X, Precision);
        Assert.Equal(541 - 300, car.Rect.Width, Precision);
    }

    [Fact]
    public void ShowsAPreviewSymbolAtHalfOpacityAndDropsTheLineFromIt()
    {
        List<CardElement> elements = Place(Car with { PreviewCogHeightM = 0.9, PreviewHeightText = "90 cm" });
        CardShape preview = Element<CardShape>(elements, "Schematic.Cog.Preview");
        Assert.Equal(Rgba.White(0.5), preview.Tint);
        Assert.Equal(GroundY - 0.9 * Scale, CenterY(preview.Rect), Precision);
        Assert.Equal(preview.Rect.Bottom, Element<CardBox>(elements, "Schematic.Dash.0").Rect.Y, Precision);
        Assert.Equal("80 cm → <#F2CF3C>90 cm</color>", Element<CardText>(elements, "Schematic.Height").Text);
    }

    [Fact]
    public void RaisesTheBeltOverAHighCog()
    {
        // The belt is the highest CoG shown plus half a wheel radius: 1.2 + 0.2, the cab's top 1.92.
        List<CardElement> elements = Place(Car with { PreviewCogHeightM = 1.2, PreviewHeightText = "120 cm" });
        double scale = 100 / 1.92;
        Assert.Equal(GroundY - 1.4 * scale, Element<CardShape>(elements, "Schematic.Body").Rect.Y, Precision);
    }

    [Fact]
    public void ClampsTheGeometryAndFallsBackWhereItIsNotFinite()
    {
        List<CardElement> elements = Place(new SchematicModel());
        CardRect rear = Element<CardShape>(elements, "Schematic.Wheel.Rear").Rect;
        CardRect front = Element<CardShape>(elements, "Schematic.Wheel.Front").Rect;
        CardRect cog = Element<CardShape>(elements, "Schematic.Cog").Rect;
        Assert.Equal(2.6 * Scale, CenterX(front) - CenterX(rear), Precision);
        Assert.Equal(0.8 * Scale, rear.Width, Precision);
        Assert.Equal(CenterX(rear) + 1.3 * Scale, CenterX(cog), Precision);
        Assert.Equal(GroundY - 0.8 * Scale, CenterY(cog), Precision);

        List<CardElement> far = Place(Car with { CogToRearAxleM = 10 });
        double farRear = CenterX(Element<CardShape>(far, "Schematic.Wheel.Rear").Rect);
        Assert.Equal(farRear + 1.25 * 2.5 * Scale, CenterX(Element<CardShape>(far, "Schematic.Cog").Rect), Precision);
    }
}
