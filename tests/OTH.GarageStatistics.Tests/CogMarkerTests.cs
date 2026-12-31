using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>The center-of-gravity marker over the live car (spec 4.12), on hand-computed screens.</summary>
public class CogMarkerTests
{
    private const double Width = 1920;
    private const double Height = 1080;

    private static readonly ScreenPoint Center = new(960, 540, 5);

    [Theory]
    [InlineData(1080, 1)]
    [InlineData(2160, 2)]
    [InlineData(720, 2.0 / 3)]
    [InlineData(400, 0.5)]
    public void ScalesByTheScreenHeightNeverBelowHalf(double screenHeight, double expected) =>
        Assert.Equal(expected, CogMarkerLayout.Unit(screenHeight), 9);

    [Theory]
    [InlineData(true, true, true, false, true)]
    [InlineData(true, true, false, false, false)]
    [InlineData(true, true, false, true, true)]
    [InlineData(true, false, true, true, false)]
    [InlineData(false, true, true, true, false)]
    public void ShowsOverTheLiveCarOnTheDrivingTabOrWhenPinned(bool shown, bool live, bool driving, bool pinned, bool expected) =>
        Assert.Equal(expected, CogMarkerLayout.Wanted(shown, live, driving ? CardTab.Driving : CardTab.Performance, pinned));

    [Fact]
    public void WritesTheHeightAndThePreviewInTheAccentColor()
    {
        Assert.Equal("Center of gravity \u00B7 52 cm", CogMarkerLayout.TagText(CardTexts.English, "52 cm", null));
        Assert.Equal("Center of gravity \u00B7 52 cm \u2192 <#F2CF3C>58 cm</color>", CogMarkerLayout.TagText(CardTexts.English, "52 cm", "58 cm"));
    }

    [Theory]
    [InlineData(0.3, 1.2, 0.8, 0.75, 0.3)]
    [InlineData(null, 1.2, 0.8, 0.75, 0.4)]
    [InlineData(null, 1.2, double.NaN, 0.75, 0.45)]
    public void TakesTheGroundFromTheContactsElseFromACogHeight(double? measured, double cogY, double live, double card, double expected) =>
        Assert.Equal(expected, CogMarkerLayout.GroundY(measured, cogY, live, card), 9);

    [Fact]
    public void CentersTheIconOnTheCogAndDashesTheLineFromItsEdgeToTheGround()
    {
        MarkerPlacement placement = Place(Center, new ScreenPoint(960, 400, 5), 100, null);

        Assert.Equal(new ScreenRect(938, 518, 44, 44), placement.Icon);
        // 140 px to the ground, 118 past the icon's edge: dashes of 8 every 14, the ninth cut to the 6 left.
        Assert.Equal(9, placement.Dashes.Count);
        Assert.Equal(new MarkerDash(960, 514, 8, -90), placement.Dashes[0]);
        Assert.Equal(new MarkerDash(960, 400 + 3, 6, -90), placement.Dashes[^1]);
    }

    [Fact]
    public void ScalesEveryPartByTheUnit()
    {
        MarkerPlacement placement = CogMarkerLayout.Place(3840, 2160, new ScreenPoint(1920, 1080, 5), new ScreenPoint(1920, 800, 5), 200, null)!;

        Assert.Equal(2, placement.Unit);
        Assert.Equal(new ScreenRect(1876, 1036, 88, 88), placement.Icon);
        Assert.Equal(new MarkerDash(1920, 1080 - 52, 16, -90), placement.Dashes[0]);
        Assert.Equal(new ScreenRect(1920 + 56, 1080 - 26, 228, 52), placement.Tag);
    }

    [Theory]
    [InlineData(33, 0)]
    [InlineData(34, 1)]
    public void DrawsNoLineWhenTheGroundIsWithinOneAndAHalfIconRadii(double distance, int expectedDashes) =>
        Assert.Equal(expectedDashes, Place(Center, new ScreenPoint(960, 540 - distance, 5), 100, null).Dashes.Count);

    [Fact]
    public void DrawsNoLineToAGroundBehindTheCamera() =>
        Assert.Empty(Place(Center, new ScreenPoint(960, 200, 0.01), 100, null).Dashes);

    [Fact]
    public void StopsTheLineAtOneHundredAndTwentyDashes()
    {
        MarkerPlacement placement = CogMarkerLayout.Place(4000, 1080, new ScreenPoint(10, 540, 5), new ScreenPoint(3990, 540, 5), 100, null)!;

        Assert.Equal(120, placement.Dashes.Count);
        Assert.All(placement.Dashes, dash => Assert.Equal(0, dash.AngleDegrees));
    }

    [Theory]
    [InlineData(960, 540, 0.01)]
    [InlineData(960, 540, -3)]
    [InlineData(3.9, 540, 5)]
    [InlineData(1916.1, 540, 5)]
    [InlineData(960, 3.9, 5)]
    [InlineData(960, 1076.1, 5)]
    public void HidesTheMarkerBehindTheCameraOrOffTheScreenLessItsMargin(double x, double y, double depth) =>
        Assert.Null(CogMarkerLayout.Place(Width, Height, new ScreenPoint(x, y, depth), new ScreenPoint(x, 0, 5), 100, null));

    [Fact]
    public void ShowsTheMarkerOnTheMarginsEdge() =>
        Assert.NotNull(CogMarkerLayout.Place(Width, Height, new ScreenPoint(4, 1076, 5), new ScreenPoint(4, 0, 5), 100, null));

    [Fact]
    public void PutsTheTagOnTheRightByDefault()
    {
        MarkerPlacement placement = Place(Center, new ScreenPoint(960, 400, 5), 100, null);

        Assert.Equal(TagSide.Right, placement.Side);
        Assert.Equal(new ScreenRect(988, 527, 114, 26), placement.Tag);
    }

    [Fact]
    public void PutsTheTagOnTheLeftWhenTheRightOneWouldCoverTheCard()
    {
        MarkerPlacement placement = Place(Center, new ScreenPoint(960, 400, 5), 100, new ScreenRect(1105, 300, 500, 500));

        Assert.Equal(TagSide.Left, placement.Side);
        Assert.Equal(new ScreenRect(818, 527, 114, 26), placement.Tag);
    }

    [Fact]
    public void KeepsTheTagOnTheRightWhenTheCardIsJustOutOfItsMargin() =>
        Assert.Equal(TagSide.Right, Place(Center, new ScreenPoint(960, 400, 5), 100, new ScreenRect(1106, 300, 500, 500)).Side);

    [Fact]
    public void PutsTheTagOnTheLeftWhenTheRightOneWouldLeaveTheScreen() =>
        Assert.Equal(TagSide.Left, Place(new ScreenPoint(1790, 540, 5), new ScreenPoint(1790, 400, 5), 100, null).Side);

    [Fact]
    public void KeepsTheTagOnTheRightWhenNeitherSideIsCleanButTheRightOneIsOnTheScreen() =>
        Assert.Equal(TagSide.Right, Place(Center, new ScreenPoint(960, 400, 5), 100, new ScreenRect(700, 300, 600, 500)).Side);

    [Fact]
    public void PutsTheTagOnTheLeftWhenNeitherSideIsCleanAndTheRightOneLeavesTheScreen() =>
        Assert.Equal(
            TagSide.Left, Place(new ScreenPoint(1790, 540, 5), new ScreenPoint(1790, 400, 5), 100, new ScreenRect(1500, 300, 200, 500)).Side);

    [Fact]
    public void PicksTheMainCameraWhenItSeesTheCar() =>
        Assert.Equal(1, CameraChoice.Pick([new(false, true, true, 9), new(true, true, true, 0)]));

    [Fact]
    public void PicksTheDeepestCameraThatSeesTheCarWhenTheMainOneDoesNot() =>
        Assert.Equal(2, CameraChoice.Pick([new(true, true, false, 5), new(false, true, true, 1), new(false, true, true, 3), new(false, false, true, 8)]));

    [Fact]
    public void FallsBackOnTheMainCameraWithoutTheCarsLayer() =>
        Assert.Equal(0, CameraChoice.Pick([new(true, true, false, 0), new(false, true, false, 4)]));

    [Fact]
    public void FindsNoCameraWhenNoneIsUsable() =>
        Assert.Null(CameraChoice.Pick([new(true, false, true, 0), new(false, false, true, 4)]));

    private static MarkerPlacement Place(ScreenPoint cog, ScreenPoint ground, double tagTextWidth, ScreenRect? card) =>
        CogMarkerLayout.Place(Width, Height, cog, ground, tagTextWidth, card)!;
}
