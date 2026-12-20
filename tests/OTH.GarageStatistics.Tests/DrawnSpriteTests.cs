using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>The pixels of the sprites the mod draws (spec 4.8); rows count from the bottom.</summary>
public class DrawnSpriteTests
{
    private const double ByteStep = 1 / 255.0;

    [Fact]
    public void DrawsTheBodyAsARoundedOutlineAroundAFaintFill()
    {
        SpritePixels body = DrawnSprites.Of(DrawnSprite.Body);
        Assert.Equal((26, 12), (body.Size, body.Border));
        Assert.Equal(0, body.Alpha(0, 0));
        Assert.Equal(0, body.Alpha(25, 25));
        Assert.Equal(1, body.Alpha(0, 13));
        Assert.Equal(1, body.Alpha(13, 25));
        Assert.Equal(0.22, body.Alpha(13, 13), ByteStep);
        Assert.Equal(1, body.Grey(13, 13));
    }

    [Fact]
    public void LeavesTheCabOpenAtTheBottom()
    {
        SpritePixels cab = DrawnSprites.Of(DrawnSprite.Cab);
        Assert.Equal((16, 7), (cab.Size, cab.Border));
        Assert.Equal(0.22, cab.Alpha(8, 0), ByteStep);
        Assert.Equal(1, cab.Alpha(0, 0));
        Assert.Equal(1, cab.Alpha(15, 0));
        Assert.Equal(1, cab.Alpha(8, 15));
        Assert.Equal(0, cab.Alpha(0, 15));
    }

    [Fact]
    public void DrawsTheWheelWithALightRimADarkTireAndAGreyHub()
    {
        SpritePixels wheel = DrawnSprites.Of(DrawnSprite.Wheel);
        Assert.Equal((64, 0), (wheel.Size, wheel.Border));
        Assert.Equal(0, wheel.Alpha(0, 0));
        Assert.Equal(1, wheel.Alpha(32, 32));
        Assert.Equal(0.55, wheel.Grey(32, 32), ByteStep);
        Assert.Equal(0.12, wheel.Grey(32, 54), ByteStep);
        Assert.Equal(0.82, wheel.Grey(32, 62), ByteStep);
    }

    [Fact]
    public void DrawsTheCogSymbolWithItsRingsAndDarkTopRightAndBottomLeftQuarters()
    {
        SpritePixels cog = DrawnSprites.Of(DrawnSprite.Cog);
        Assert.Equal(0.12, cog.Grey(40, 40), ByteStep);
        Assert.Equal(0.12, cog.Grey(24, 24), ByteStep);
        Assert.Equal(0.95, cog.Grey(24, 40), ByteStep);
        Assert.Equal(0.95, cog.Grey(40, 24), ByteStep);
        Assert.Equal(0.12, cog.Grey(32, 58), ByteStep);
        Assert.Equal(0.95, cog.Grey(32, 62), ByteStep);
        Assert.Equal(0, cog.Alpha(0, 0));
    }
}
