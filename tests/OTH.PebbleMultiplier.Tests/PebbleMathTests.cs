using Xunit;

namespace OTH.PebbleMultiplier.Tests;

public class PebbleMathTests
{
    private const uint Money = 1608550983;
    private const uint OtherItem = 42;

    [Theory]
    [InlineData(10, 2, 20)]
    [InlineData(10, 5, 50)]
    [InlineData(7, 1, 7)]
    public void MultipliesAGain(int count, int multiplier, int expected)
    {
        Assert.Equal(expected, PebbleMath.Multiply(count, multiplier));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void LeavesANonPositiveCountUnchanged(int count)
    {
        Assert.Equal(count, PebbleMath.Multiply(count, 3));
    }

    [Fact]
    public void SaturatesInsteadOfOverflowing()
    {
        Assert.Equal(int.MaxValue, PebbleMath.Multiply(int.MaxValue / 2 + 1, 2));
    }

    [Fact]
    public void MultipliesPebblesAddedDuringPlay()
    {
        Assert.Equal(30, PebbleMath.CountToAdd(Money, Money, buildingProfile: false, count: 15, multiplier: 2));
    }

    [Fact]
    public void LeavesOtherItemsUnchanged()
    {
        Assert.Equal(15, PebbleMath.CountToAdd(OtherItem, Money, buildingProfile: false, count: 15, multiplier: 2));
    }

    [Fact]
    public void LeavesPebblesWrittenIntoAProfileUnchanged()
    {
        Assert.Equal(15, PebbleMath.CountToAdd(Money, Money, buildingProfile: true, count: 15, multiplier: 2));
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(5, 5)]
    [InlineData(0, 1)]
    [InlineData(-3, 1)]
    public void UsesOneForAMultiplierBelowOne(int configured, int expected)
    {
        Assert.Equal(expected, PebbleMath.EffectiveMultiplier(configured));
    }
}
