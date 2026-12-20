using System;
using System.Collections.Generic;

namespace OTH.GarageStatistics.Core;

/// <summary>A point projected on the screen: pixels from the bottom-left corner, and its depth in front of the camera.</summary>
internal readonly record struct ScreenPoint(double X, double Y, double Depth);

/// <summary>A rectangle on the screen, in pixels: its bottom-left corner, y up.</summary>
internal readonly record struct ScreenRect(double X, double Y, double Width, double Height)
{
    public double Right => X + Width;

    public double Top => Y + Height;

    public ScreenRect Grown(double margin) => new(X - margin, Y - margin, Width + 2 * margin, Height + 2 * margin);

    public bool Overlaps(ScreenRect other) => X < other.Right && other.X < Right && Y < other.Top && other.Y < Top;

    /// <summary>Whether this rectangle lies inside <paramref name="outer"/>, edges included.</summary>
    public bool Inside(ScreenRect outer) => X >= outer.X && Right <= outer.Right && Y >= outer.Y && Top <= outer.Top;
}

internal enum TagSide
{
    Right,
    Left,
}

/// <summary>One dash of the line to the ground: its center, its length along the line and the line's angle, counterclockwise.</summary>
internal readonly record struct MarkerDash(double CenterX, double CenterY, double Length, double AngleDegrees);

/// <summary>Where the marker's parts go on the screen; <paramref name="Unit"/> is u, the size every part scales by.</summary>
internal sealed record MarkerPlacement(double Unit, ScreenRect Icon, IReadOnlyList<MarkerDash> Dashes, ScreenRect Tag, TagSide Side);

/// <summary>
/// The center-of-gravity marker drawn over the live car (spec 4.12, F9): when it is wanted, its tag's text, and where
/// its icon, dashed line to the ground and tag go on the screen, in units of u = max(0.5, screen height / 1080).
/// </summary>
internal static class CogMarkerLayout
{
    public const double IconWidth = 44;
    public const double DashThickness = 3;
    public const double OutlineWidth = 1;
    public const double TagHeight = 26;
    public const double TagPadding = 7;
    public const double TagTextSize = 18;
    public const string TagPrefix = "Center of gravity \u00B7 ";

    public static readonly Rgba DashColor = Rgba.White(0.95);
    public static readonly Rgba OutlineColor = Rgba.Black(0.75);
    public static readonly Rgba TagPanel = new(0.07, 0.086, 0.11, 0.82);
    public static readonly Rgba TagTextColor = new(0.93, 0.92, 0.9);

    private const double ReferenceHeight = 1080;
    private const double MinUnit = 0.5;
    private const double IconRadius = IconWidth / 2;
    private const double MinLineShare = 1.5;
    private const double DashLength = 8;
    private const double DashGap = 6;
    private const int MaxDashes = 120;
    private const double TagGap = 6;
    private const double ScreenMargin = 4;
    private const double MinDepth = 0.01;

    /// <summary>The marker shows over the live car on the Driving tab, or on either tab once pinned.</summary>
    public static bool Wanted(bool cardShown, bool showsLiveCar, CardTab tab, bool pinned) =>
        cardShown && showsLiveCar && (tab == CardTab.Driving || pinned);

    public static double Unit(double screenHeight) => Math.Max(MinUnit, screenHeight / ReferenceHeight);

    /// <summary>"Center of gravity · 52 cm", with " → 58 cm" in the accent color while a part moves it.</summary>
    public static string TagText(string heightText, string? previewHeightText) =>
        TagPrefix + heightText + (previewHeightText is null ? "" : $" \u2192 <{CardColors.Accent.Hex}>{previewHeightText}</color>");

    /// <summary>
    /// The ground's height in the car's frame: the wheels' contacts when they gave one, else the CoG's height less the
    /// live car's own CoG height, else less the card's.
    /// </summary>
    public static double GroundY(double? measuredGroundY, double cogLocalY, double liveCogHeightM, double cardCogHeightM)
    {
        if (measuredGroundY is { } measured)
        {
            return measured;
        }

        return cogLocalY - (double.IsFinite(liveCogHeightM) ? liveCogHeightM : cardCogHeightM);
    }

    /// <summary>
    /// Places the marker; null hides it, when the CoG is behind the camera or off the screen less its margin.
    /// <paramref name="tagTextWidth"/> is the tag text's width at <see cref="TagTextSize"/> u; <paramref name="card"/>
    /// is the card's rectangle, which the tag avoids.
    /// </summary>
    public static MarkerPlacement? Place(
        double screenWidth, double screenHeight, ScreenPoint cog, ScreenPoint ground, double tagTextWidth, ScreenRect? card)
    {
        double unit = Unit(screenHeight);
        double margin = ScreenMargin * unit;
        var screen = new ScreenRect(0, 0, screenWidth, screenHeight);
        ScreenRect visible = screen.Grown(-margin);
        if (cog.Depth <= MinDepth || cog.X < visible.X || cog.X > visible.Right || cog.Y < visible.Y || cog.Y > visible.Top)
        {
            return null;
        }

        double radius = IconRadius * unit;
        var icon = new ScreenRect(cog.X - radius, cog.Y - radius, 2 * radius, 2 * radius);
        IReadOnlyList<MarkerDash> dashes = ground.Depth > MinDepth ? Dashes(cog, ground, unit) : [];

        double tagWidth = tagTextWidth + 2 * TagPadding * unit;
        double tagHeight = TagHeight * unit;
        double offset = radius + TagGap * unit;
        var right = new ScreenRect(cog.X + offset, cog.Y - tagHeight / 2, tagWidth, tagHeight);
        var left = new ScreenRect(cog.X - offset - tagWidth, cog.Y - tagHeight / 2, tagWidth, tagHeight);
        ScreenRect? avoided = card?.Grown(margin);
        bool rightOnScreen = right.Inside(visible);
        bool rightClean = rightOnScreen && avoided?.Overlaps(right) != true;
        bool leftClean = left.Inside(visible) && avoided?.Overlaps(left) != true;
        // When neither side is clean, the left one only takes the tag back onto the screen.
        bool onLeft = !rightClean && (leftClean || !rightOnScreen);
        return new MarkerPlacement(unit, icon, dashes, onLeft ? left : right, onLeft ? TagSide.Left : TagSide.Right);
    }

    // From the icon's edge to the ground, when the ground is far enough from the icon's center to leave a line.
    private static List<MarkerDash> Dashes(ScreenPoint cog, ScreenPoint ground, double unit)
    {
        var dashes = new List<MarkerDash>();
        double dx = ground.X - cog.X, dy = ground.Y - cog.Y;
        double distance = Math.Sqrt(dx * dx + dy * dy);
        double radius = IconRadius * unit;
        if (distance <= MinLineShare * radius)
        {
            return dashes;
        }

        double ux = dx / distance, uy = dy / distance;
        double angle = Math.Atan2(dy, dx) * 180 / Math.PI;
        double length = distance - radius;
        double dash = DashLength * unit, step = (DashLength + DashGap) * unit;
        for (double start = 0; start < length && dashes.Count < MaxDashes; start += step)
        {
            double piece = Math.Min(dash, length - start);
            double along = radius + start + piece / 2;
            dashes.Add(new MarkerDash(cog.X + ux * along, cog.Y + uy * along, piece, angle));
        }

        return dashes;
    }
}

/// <summary>What the marker knows of a camera to choose one (spec 4.12).</summary>
internal readonly record struct CameraCandidate(bool IsMain, bool Usable, bool SeesCarLayer, double Depth);

internal static class CameraChoice
{
    /// <summary>
    /// The camera that draws the car: the main one when usable and it sees the car's layer, else the deepest usable
    /// one that sees it, else the main one when usable; null for none. Usable means active, enabled, of the game
    /// type, drawing to the screen.
    /// </summary>
    public static int? Pick(IReadOnlyList<CameraCandidate> cameras)
    {
        int? main = null, deepest = null;
        for (int index = 0; index < cameras.Count; index++)
        {
            CameraCandidate camera = cameras[index];
            if (!camera.Usable)
            {
                continue;
            }

            if (camera.IsMain)
            {
                if (camera.SeesCarLayer)
                {
                    return index;
                }

                main = index;
            }
            else if (camera.SeesCarLayer && (deepest is not { } best || camera.Depth > cameras[best].Depth))
            {
                deepest = index;
            }
        }

        return deepest ?? main;
    }
}
