using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>Parts on a car: one part's delta, the owned configuration, the live car against its inventory, the preview.</summary>
public class PartTests
{
    private const double Precision = 1e-9;

    private static readonly EngineData TierZero = new([new(1000, 200), new(3000, 300), new(5000, 250)], 5000, 100);
    private static readonly EngineData TierOne = new([new(1000, 300), new(3000, 400), new(5000, 350)], 5500, 120);
    private static readonly EngineData Unlimited = new([new(1000, 300), new(3000, 400), new(5000, 350)], 5500, null);

    private static readonly PartContext Context = new([TierZero, TierOne, null, Unlimited], new TireGrip(1.0, 1.1, 0, 0.1, 0.25), 30);

    private static readonly CarSpec Car = new()
    {
        Id = "Car_Test",
        TorqueCurve = TierZero.TorqueCurve,
        MaxRpm = 5000,
        SpeedLimitKmh = 100,
        TireLateralGrip = 1.0,
        TireLongitudinalGrip = 1.1,
        CogHeightM = 0.8,
        GroundClearanceM = 0.25,
        WinchRangeM = 30,
    };

    private static CarPart Part(string id, params PartEffect[] effects) => new(id, effects);

    private static PartEffect Engine(int tier) => new(EffectKind.Engine, Tier: tier);

    private static PartEffect Wheel(int tier) => new(EffectKind.Wheel, Tier: tier);

    private static PartEffect Lift(double modifier) => new(EffectKind.Lift, Modifier: modifier);

    private static PartEffect Winch(double modifier) => new(EffectKind.Winch, Modifier: modifier);

    private static PartEffect Kind(EffectKind kind) => new(kind);

    [Fact]
    public void AnEnginePartTakesItsTier()
    {
        Assert.Same(TierOne, PartDeltas.Of(Part("E1", Engine(1)), Context, Car, 0)!.Engine);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)] // its curve is empty
    [InlineData(3)] // it has no speed limiter while the car has one
    [InlineData(4)] // the car has no such tier
    public void AnEnginePartIsUnknownWhenItsTierCannotBeShown(int tier)
    {
        Assert.Null(PartDeltas.Of(Part("E", Engine(tier)), Context, Car, 0));
    }

    [Fact]
    public void AnEngineWithoutLimiterIsKnownOnACarWithoutOne()
    {
        Assert.Same(Unlimited, PartDeltas.Of(Part("E3", Engine(3)), Context, Car with { SpeedLimitKmh = null }, 0)!.Engine);
    }

    [Fact]
    public void AWheelPartGivesItsTiersGrip()
    {
        SpecDelta delta = PartDeltas.Of(Part("W2", Wheel(2)), Context, Car, 0)!;
        Assert.Equal(1.25, delta.LateralGrip!.Value, Precision);
        Assert.Equal(1.35, delta.LongitudinalGrip!.Value, Precision);
    }

    [Fact]
    public void ALiftRaisesFromTheMountedLift()
    {
        Assert.Equal(0.3, PartDeltas.Of(Part("L", Lift(0.6)), Context, Car, 0.2)!.LiftRaiseM, Precision);
        Assert.Null(PartDeltas.Of(Part("L", Lift(0.6)), Context, Car, null));
    }

    [Fact]
    public void AWinchMultipliesThePrefabsRange()
    {
        Assert.Equal(45, PartDeltas.Of(Part("Wi", Winch(1.5)), Context, Car, 0)!.WinchRangeM!.Value, Precision);
        Assert.Null(PartDeltas.Of(Part("Wi", Winch(1.5)), Context with { PrefabWinchRangeM = null }, Car, 0));
        Assert.Null(PartDeltas.Of(Part("Wi", Winch(0)), Context, Car, 0));
    }

    [Fact]
    public void FlagsCosmeticsAndUnknownEffects()
    {
        SpecDelta delta = PartDeltas.Of(Part("P", Kind(EffectKind.Protection), Kind(EffectKind.WaterResistance)), Context, Car, 0)!;
        Assert.True(delta.UnderbodyProtection);
        Assert.True(delta.WaterResistance);
        Assert.True(PartDeltas.Of(Part("C", Kind(EffectKind.Neutral)), Context, Car, 0)!.IsEmpty);
        Assert.True(PartDeltas.Of(Part("N"), Context, Car, 0)!.IsEmpty);
        Assert.Null(PartDeltas.Of(Part("U", Kind(EffectKind.Protection), new PartEffect(EffectKind.Unknown, TypeName: "X")), Context, Car, 0));
    }

    [Fact]
    public void MergesAPartsEffectsInOrder()
    {
        SpecDelta delta = PartDeltas.Of(Part("M", Engine(0), Lift(0.2), Engine(1), Lift(0.2)), Context, Car, 0)!;
        Assert.Same(TierOne, delta.Engine);
        Assert.Equal(0.3, delta.LiftRaiseM, Precision);
    }

    [Fact]
    public void TheOwnedConfigurationAddsEveryMountedPartFromNoLift()
    {
        SpecDelta delta = PartDeltas.Owned(Car, [Part("L1", Lift(0.2)), Part("L2", Lift(0.4)), Part("S", Kind(EffectKind.Protection))], Context)!;
        Assert.Equal(0.45, delta.LiftRaiseM, Precision);
        Assert.True(delta.UnderbodyProtection);
        Assert.True(PartDeltas.Owned(Car, [], Context)!.IsEmpty);
        Assert.Null(PartDeltas.Owned(Car, [Part("S", Kind(EffectKind.Protection)), Part("E", Engine(4))], Context));
    }

    [Fact]
    public void TheMountedLiftIsTheLargest()
    {
        Assert.Equal(0.4, PartDeltas.MountedLift([Part("L1", Lift(0.2)), Part("L2", Lift(0.4), Wheel(1))]), Precision);
        Assert.Equal(0, PartDeltas.MountedLift([Part("W", Wheel(1))]));
    }

    [Fact]
    public void PreviewsAPartNotMountedYet()
    {
        CarPart lift = Part("L2", Lift(0.6));
        var preview = Assert.IsType<PartPreview.Change>(PartDeltas.Preview(lift, [Part("L1", Lift(0.2))], Car, Context));
        Assert.Equal(0.3, preview.Delta.LiftRaiseM, Precision);
        Assert.IsType<PartPreview.None>(PartDeltas.Preview(lift, [Part("L2", Lift(0.6))], Car, Context));
        Assert.IsType<PartPreview.None>(PartDeltas.Preview(null, [], Car, Context));
        Assert.IsType<PartPreview.None>(PartDeltas.Preview(Part("C", Kind(EffectKind.Neutral)), [], Car, Context));
        Assert.IsType<PartPreview.Unknown>(PartDeltas.Preview(Part("U", Kind(EffectKind.Unknown)), [], Car, Context));
        Assert.IsType<PartPreview.Unknown>(PartDeltas.Preview(lift, null, Car, Context));
        Assert.IsType<PartPreview.Change>(PartDeltas.Preview(Part("S", Kind(EffectKind.Protection)), null, Car, Context));
    }

    [Fact]
    public void GroupsTheBestOfEachKind()
    {
        MountedGroups groups = MountedGroups.Of([Part("E", Engine(1), Lift(0.2)), Part("E2", Engine(2)), Part("W", Kind(EffectKind.WaterResistance))]);
        Assert.Equal(new MountedGroups(2, null, 0.2, null, false, true), groups);
    }

    [Fact]
    public void TheLiveCarFollowsWhatTheInventoryMounted()
    {
        var carried = new MountedGroups(0, 1, 0.2, null, false, false);
        Assert.True(MountedGroups.CarriedToInventory(carried, carried, Context, Car)!.IsEmpty);

        SpecDelta delta = MountedGroups.CarriedToInventory(carried, new MountedGroups(1, 2, 0.6, 2, true, true), Context, Car)!;
        Assert.Same(TierOne, delta.Engine);
        Assert.Equal(1.25, delta.LateralGrip!.Value, Precision);
        Assert.Equal(0.3, delta.LiftRaiseM, Precision);
        Assert.Equal(60, delta.WinchRangeM!.Value, Precision);
        Assert.True(delta.UnderbodyProtection);
        Assert.True(delta.WaterResistance);

        var bare = new MountedGroups(null, null, null, null, false, false);
        Assert.Equal(0.3, MountedGroups.CarriedToInventory(bare, bare with { LiftModifier = 0.4 }, Context, Car)!.LiftRaiseM, Precision);
        Assert.True(MountedGroups.CarriedToInventory(carried, carried with { LiftModifier = 0.20005 }, Context, Car)!.IsEmpty);
    }

    [Fact]
    public void TheLiveCarComparisonIsUnknownWhenTheInventoryLacksAGroupTheCarCarries()
    {
        var bare = new MountedGroups(null, null, null, null, false, false);
        Assert.Null(MountedGroups.CarriedToInventory(bare with { EngineTier = 1 }, bare, Context, Car));
        Assert.Null(MountedGroups.CarriedToInventory(bare with { WheelTier = 1 }, bare, Context, Car));
        Assert.Null(MountedGroups.CarriedToInventory(bare with { LiftModifier = 0.2 }, bare, Context, Car));
        Assert.Null(MountedGroups.CarriedToInventory(bare with { WinchModifier = 1 }, bare, Context, Car));
        Assert.Null(MountedGroups.CarriedToInventory(bare with { Protection = true }, bare, Context, Car));
        Assert.Null(MountedGroups.CarriedToInventory(bare with { WaterResistance = true }, bare, Context, Car));
        Assert.Null(MountedGroups.CarriedToInventory(bare, bare with { EngineTier = 4 }, Context, Car));
        Assert.Null(MountedGroups.CarriedToInventory(bare, bare with { WinchModifier = 1 }, Context with { PrefabWinchRangeM = null }, Car));
    }

    [Fact]
    public void TheModelShowsWhatThePreviewChanges()
    {
        CarSpec car = CardTestCars.Car;
        CarSpec stronger = car with
        {
            TorqueCurve = [.. car.TorqueCurve.Select(point => point with { TorqueNm = 2 * point.TorqueNm })],
            HasUnderbodyProtection = false,
            HasWaterResistance = true,
        };
        var scale = new StatScale { PowerToWeight = new StatRange(0, 200) };
        CardModel model = CardModels.Of(car, scale, new DisplayFormat(Units.Metric, CardTexts.English), "Test", null, true, stronger, effectUnknown: false);

        BarRow acceleration = Assert.Single(model.Bars, bar => bar.Key == "Acceleration");
        Assert.Equal((33, 65), (acceleration.Value, acceleration.Preview!.Value)); // 65.5 then 131 kW/t
        Assert.All(model.Bars.Where(bar => bar.Key != "Acceleration"), bar => Assert.Null(bar.Preview));
        DataRow torque = Assert.Single(model.Rows, row => row.Key == "Torque");
        Assert.Equal(("300 Nm", "600 Nm", RowTone.Gain), (torque.Value, torque.Preview, torque.Tone));
        Assert.Null(Assert.Single(model.Rows, row => row.Key == "Weight").Preview);
        Assert.Equal(model.PerformanceIndex + 72, model.PreviewPerformanceIndex); // 9 × 0.25 × 32
        Assert.False(model.SkidPlates);
        Assert.True(model.WaterResistant);
    }

    [Fact]
    public void TheModelHasNoPreviewWhenThePartChangesNothingShown()
    {
        CarSpec car = CardTestCars.Car;
        CardModel model = CardModels.Of(car, new StatScale(), new DisplayFormat(Units.Metric, CardTexts.English), "Test", null, true, car with { WinchRangeM = 50 }, true);
        Assert.All(model.Bars, bar => Assert.Null(bar.Preview));
        Assert.All(model.Rows, row => Assert.Null(row.Preview));
        Assert.Null(model.PreviewPerformanceIndex);
        Assert.Null(model.PreviewClassLetter);
        Assert.True(model.EffectUnknown);
    }

    [Theory]
    [InlineData("#8BE083")]
    [InlineData("#F2CF3C")]
    [InlineData("#000000")]
    public void WritesAColorAsATag(string hex)
    {
        Assert.Equal(hex, Rgba.FromHex(hex).Hex);
    }
}
