using OTH.PerformanceTuning.Core;
using Xunit;

namespace OTH.PerformanceTuning.Tests;

public class LoweredValueTests
{
    private readonly LoweredValue value = new();

    [Fact]
    public void LowersAValueAboveTheLimitOnce()
    {
        Assert.Equal(1.5f, value.Next(2, 1.5f));
        Assert.Null(value.Next(1.5f, 1.5f));
        Assert.Equal(2, value.Game);
    }

    [Fact]
    public void NeverRaisesAValueUnderTheLimit()
    {
        Assert.Null(value.Next(0.7f, 1.5f));
    }

    [Fact]
    public void FollowsTheLimitFromTheGamesOwnValue()
    {
        value.Next(200, 50);

        Assert.Equal(120, value.Next(50, 120));
        Assert.Equal(200, value.Next(120, 500));
    }

    [Fact]
    public void GivesTheGamesValueBackWithoutALimit()
    {
        value.Next(2, 1.5f);

        Assert.Equal(2, value.Next(1.5f, LoweredValue.NoLimit));
        Assert.Null(value.Next(2, LoweredValue.NoLimit));
    }

    [Fact]
    public void TakesAValueItDidNotWriteForTheGamesNewOne()
    {
        value.Next(2, 1.5f);

        Assert.Null(value.Next(1, 1.5f));
        Assert.Equal(1, value.Game);
        Assert.Null(value.Next(1, LoweredValue.NoLimit));
    }

    [Fact]
    public void LowersAgainWhatTheGamePutBack()
    {
        value.Next(200, 70);

        Assert.Equal(70, value.Next(200, 70));
    }
}
