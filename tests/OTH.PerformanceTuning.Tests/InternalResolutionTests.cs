using OTH.PerformanceTuning.Core;
using Xunit;

namespace OTH.PerformanceTuning.Tests;

public class InternalResolutionTests
{
    // The factors the game gave on 2026-12-28 for Quality and Balanced, and the widths of a 3840 display.
    [Theory]
    [InlineData(1.5f, 0.94f, 2406)]
    [InlineData(1.7f, 0.94f, 2123)]
    public void TakesAShareOfTheModesOwn(float factor, float setting, int width)
    {
        Assert.Equal(width, (int)(3840 * InternalResolution.Share(factor, setting)!.Value));
    }

    [Fact]
    public void StopsAtHalfOfTheDisplay()
    {
        Assert.Equal(0.5f, InternalResolution.Share(1.7f, 0.6f));
    }

    [Theory]
    [InlineData(1.7f, 1)] // The setting at the game's own value.
    [InlineData(1, 0.94f)] // Native.
    [InlineData(2, 0.94f)] // Performance.
    [InlineData(3, 0.94f)] // Ultra Performance.
    public void LeavesTheModeAloneWhereTheSettingHasNoEffect(float factor, float setting)
    {
        Assert.Null(InternalResolution.Share(factor, setting));
    }
}
