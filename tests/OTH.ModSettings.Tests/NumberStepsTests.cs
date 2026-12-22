using OTH.ModSettings.Core;
using Xunit;

namespace OTH.ModSettings.Tests;

public class NumberStepsTests
{
    [Theory]
    [InlineData(false, 0, 1, 0.05)]
    [InlineData(false, 0, 3, 0.1)]
    [InlineData(false, 0, 100, 5)]
    [InlineData(false, 0, 0.6, 0.02)]
    [InlineData(true, 1, 16, 1)]
    [InlineData(true, 0, 1000, 50)]
    public void GivesARoundStepForBounds(bool whole, double min, double max, double expected) =>
        Assert.Equal(expected, NumberSteps.For(whole, (min, max), 0), 9);

    [Theory]
    [InlineData(false, 1000, 50)]
    [InlineData(false, 0, 0.1)]
    [InlineData(true, 0, 1)]
    [InlineData(true, 2, 1)]
    public void GivesARoundStepFromTheDefaultWithoutBounds(bool whole, double defaultValue, double expected) =>
        Assert.Equal(expected, NumberSteps.For(whole, null, defaultValue), 9);

    [Theory]
    [InlineData(0.5, 1, 0.05, 0.55)]
    [InlineData(0.07, 1, 0.05, 0.1)]
    [InlineData(0.07, -1, 0.05, 0.05)]
    [InlineData(0.98, 1, 0.05, 1)]
    [InlineData(0, -1, 0.05, 0)]
    public void MovesToTheNextMultipleWithinTheBounds(double value, int direction, double step, double expected) =>
        Assert.Equal(expected, NumberSteps.Move(value, direction, step, (0, 1)));

    [Fact]
    public void MovesAFloatByAWholeStepDespiteItsNoise()
    {
        Assert.Equal(0.75, NumberSteps.Move(0.7f, 1, 0.05, (0, 1)));
        Assert.Equal(0.65, NumberSteps.Move(0.7f, -1, 0.05, (0, 1)));
    }

    [Theory]
    [InlineData(0, 0.2)]
    [InlineData(1, 3)]
    [InlineData(0.5, 1.6)]
    public void GivesTheValueAtAPlaceOnTheBar(double fraction, double expected) =>
        Assert.Equal(expected, NumberSteps.At(fraction, 0.1, (0.2, 3)));

    [Fact]
    public void WritesAFloatWithoutItsNoiseInTheLanguage()
    {
        Assert.Equal("0.7", NumberSteps.Format(0.7f, french: false));
        Assert.Equal("0,7", NumberSteps.Format(0.7f, french: true));
        Assert.Equal("4096", NumberSteps.Format(4096, french: true));
    }

    [Theory]
    [InlineData("0,5", 0.5)]
    [InlineData(" -1.25 ", -1.25)]
    [InlineData("1e5", null)]
    [InlineData("abc", null)]
    [InlineData("", null)]
    public void ReadsATypedNumber(string text, double? expected) => Assert.Equal(expected, NumberSteps.Parse(text));
}
