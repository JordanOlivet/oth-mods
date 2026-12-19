using System;
using System.Linq;
using OTH.CoDriver.Core;
using Xunit;

namespace OTH.CoDriver.Tests;

public class UiPathTests
{
    [Fact]
    public void ANameAloneIsTheRoot()
    {
        UiPath path = UiPath.Parse("Button - Singleplayer");

        Assert.Equal("Button - Singleplayer", path.Root);
        Assert.Empty(path.Steps);
    }

    [Fact]
    public void StepsDownByNameOrByPlace()
    {
        UiPath path = UiPath.Parse("RegionSelectionMenu(Clone)/Viewport/#1/#12");

        Assert.Equal("RegionSelectionMenu(Clone)", path.Root);
        Assert.Equal(
            new[] { new UiPathStep("Viewport", 0), new UiPathStep(null, 1), new UiPathStep(null, 12) },
            path.Steps.ToArray());
        Assert.Equal("RegionSelectionMenu(Clone)/Viewport/#1/#12", path.Text);
    }

    [Theory]
    [InlineData("/Menu")]
    [InlineData("Menu//Play")]
    [InlineData("Menu/")]
    [InlineData("Menu/#")]
    [InlineData("Menu/#-1")]
    [InlineData("Menu/#one")]
    public void RefusesAWrongPath(string text)
    {
        Assert.Throws<ArgumentException>(() => UiPath.Parse(text));
    }
}
