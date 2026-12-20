using System;
using System.Collections.Generic;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

internal static class CardTestCars
{
    /// <summary>178 PS at 5000 rpm, 300 Nm, 2000 kg, three gears, a 0.8 m wheel, skid plates.</summary>
    public static readonly CarSpec Car = new()
    {
        Id = "Car_Test",
        Name = "Test",
        MassKg = 2000,
        TorqueCurve = [new(1000, 200), new(3000, 300), new(5000, 250)],
        MaxRpm = 5000,
        ForwardGearRatios = [4, 2, 1],
        HighRangeRatio = 4,
        LowRangeRatio = 10,
        DrivelineEfficiency = 0.9,
        Drive = DriveKind.FourWheelPartTime,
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
        HasUnderbodyProtection = true,
    };
}

public class CardRulesTests
{
    private static CardSubject Choose(Highlight highlight, string? live, bool liveExists = false, bool garage = true, string? menuCar = null, bool stockVsStock = false) =>
        CardSubject.Choose(highlight, live, liveExists || live is not null, garage, menuCar, stockVsStock);

    [Fact]
    public void ShowsTheHighlightedCarLiveWhenItIsTheLiveCar()
    {
        Assert.Equal(new CardSubject.Live("Car_A"), Choose(new Highlight.Car("car_a"), "Car_A"));
    }

    [Fact]
    public void ShowsAnotherHighlightedCarOffTheCar()
    {
        Assert.Equal(new CardSubject.OffTheCar("Car_B", false), Choose(new Highlight.Car("Car_B"), "Car_A"));
        Assert.Equal(new CardSubject.OffTheCar("Car_B", false), Choose(new Highlight.Car("Car_B"), null));
    }

    [Fact]
    public void ForcesStockWhenComparingStockVersusStock()
    {
        Assert.Equal(new CardSubject.OffTheCar("Car_A", true), Choose(new Highlight.Car("Car_A"), "Car_A", stockVsStock: true));
    }

    [Fact]
    public void HidesWhileTheHighlightCannotBeRead()
    {
        Assert.Equal(new CardSubject.Hidden(1), Choose(new Highlight.Unreadable(), "Car_A"));
        Assert.Equal(new CardSubject.Hidden(null), Choose(new Highlight.NotInCatalog(), "Car_A"));
    }

    [Fact]
    public void ShowsTheLiveCarWithNothingHighlighted()
    {
        Assert.Equal(new CardSubject.Live("Car_A"), Choose(new Highlight.None(), "Car_A", menuCar: "Car_C"));
    }

    [Fact]
    public void ShowsTheMenusCarInAGarageWithoutALiveCar()
    {
        Assert.Equal(new CardSubject.OffTheCar("Car_C", false), Choose(new Highlight.None(), null, menuCar: "Car_C"));
    }

    [Theory]
    [InlineData(true, true, "Car_C")]
    [InlineData(false, false, "Car_C")]
    [InlineData(false, true, null)]
    public void HidesAndRetriesWhenNoCarCanBeShown(bool liveExists, bool garage, string? menuCar)
    {
        Assert.Equal(new CardSubject.Hidden(5), Choose(new Highlight.None(), null, liveExists, garage, menuCar));
    }

    [Theory]
    [InlineData(0.75, 25)]
    [InlineData(0.99, 1)]
    [InlineData(0.996, null)]
    [InlineData(1, null)]
    [InlineData(1.2, null)]
    [InlineData(double.NaN, null)]
    public void ShowsTheDamageLineFromOnePercentOfTorqueLost(double multiplier, int? expected)
    {
        Assert.Equal(expected, CarDamage.LostTorquePercent(multiplier));
    }

    [Theory]
    [InlineData(5, 10, 0.5)]
    [InlineData(20, 10, 1)]
    [InlineData(-1, 10, 0)]
    public void ReadsTheDamageShareWithinZeroToOne(double amount, double max, double expected)
    {
        Assert.Equal(expected, CarDamage.Share(amount, max));
    }

    [Fact]
    public void WritesTheDamageLineWithTheMinusSign()
    {
        Assert.Equal("Damage: −25% torque", CarDamage.Line(25));
    }

    [Fact]
    public void DrawsInAsciiTheCharactersTheFontLacks()
    {
        GlyphFallback fallback = GlyphFallback.For(character => character is not ('→' or '·' or '″'));
        Assert.Equal("a -> b - 31.5\" c", fallback.Apply("a → b · 31.5″ c"));
        Assert.Equal("−3 —", fallback.Apply("−3 —"));
        Assert.Equal(['″', '→', '·'], fallback.Missing);
    }

    [Fact]
    public void KeepsEveryCharacterAFullFontHas()
    {
        GlyphFallback fallback = GlyphFallback.For(_ => true);
        Assert.Equal("−1 ″ — → ·", fallback.Apply("−1 ″ — → ·"));
        Assert.Empty(fallback.Missing);
    }

    [Fact]
    public void TurnsTheModOffAtTheFirstUnexpectedException()
    {
        var warnings = new List<string>();
        int disabled = 0, runs = 0;
        var guard = new ModGuard("OTH.Test", warnings.Add, () => disabled++);
        guard.Run("first", () => runs++);
        guard.Run("the hook", () => throw new InvalidOperationException("boom"));
        guard.Run("after", () => runs++);
        Assert.Equal(1, runs);
        Assert.True(guard.Disabled);
        Assert.Equal(1, disabled);
        string warning = Assert.Single(warnings);
        Assert.StartsWith("OTH.Test disabled after error in the hook: System.InvalidOperationException: boom", warning, StringComparison.Ordinal);
    }

    [Fact]
    public void KeepsTheGamesCallSafeWhenTakingTheCardDownFailsToo()
    {
        var warnings = new List<string>();
        var guard = new ModGuard("OTH.Test", warnings.Add, () => throw new System.IO.IOException("settings locked"));
        guard.Run("the hook", () => throw new InvalidOperationException("boom"));
        Assert.True(guard.Disabled);
        Assert.Equal(2, warnings.Count);
        Assert.StartsWith("OTH.Test could not take the card down after that error: System.IO.IOException: settings locked", warnings[1], StringComparison.Ordinal);
    }

    [Fact]
    public void MeasuresTheGroundFromTheGroundedWheels()
    {
        Assert.Equal(0.15, CarLayout.ContactGroundY([(true, new(1, 0.1, 1)), (true, new(-1, 0.2, -1)), (false, new(0, 3, 0))])!.Value, 1e-9);
    }

    [Fact]
    public void FallsBackWhenTheContactsDisagreeOrAreTooFew()
    {
        Assert.Null(CarLayout.ContactGroundY([(true, new(1, 0.1, 1)), (false, new(-1, 0.1, -1))]));
        Assert.Null(CarLayout.ContactGroundY([(true, new(1, 0.1, 1)), (true, new(-1, 0.26, -1))]));
        Assert.Null(CarLayout.ContactGroundY([(true, new(1, 0.1, 1)), (true, new(7, 0.1, 0))]));
    }

    [Fact]
    public void ReadsTheGamesTextColorOrAReadableOne()
    {
        Assert.Equal(242 / 255.0, Rgba.FromHex("#F2CF3C").R, 1e-12);
        Assert.Equal(CardColors.ReadableText, CardColors.TextFrom(new Rgba(0.2, 0.2, 0.2)));
        Assert.Equal(new Rgba(0.9, 0.8, 0.7, 1), CardColors.TextFrom(new Rgba(0.9, 0.8, 0.7, 0.5)));
        Assert.Equal(new Rgba(0.72, 0.36, 0, 1), CardColors.Dim(new Rgba(1, 0.5, 0, 0.3)));
    }
}
