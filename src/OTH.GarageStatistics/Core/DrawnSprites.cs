using System;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// A square sprite's RGBA32 pixels, rows from the bottom up as a Unity texture takes them, and its nine-slice border in
/// pixels on every side (0 for a sprite that stretches whole).
/// </summary>
internal sealed record SpritePixels(int Size, int Border, byte[] Rgba)
{
    /// <summary>The alpha of the pixel at column <paramref name="x"/>, row <paramref name="y"/> from the bottom, 0..1.</summary>
    public double Alpha(int x, int y) => Rgba[Index(x, y) + 3] / 255.0;

    /// <summary>The red channel of a pixel, 0..1: the sprites are grey, so it is the pixel's lightness.</summary>
    public double Grey(int x, int y) => Rgba[Index(x, y)] / 255.0;

    private int Index(int x, int y) => (y * Size + x) * 4;
}

/// <summary>
/// The pixels of the sprites the schematic and the marker draw (spec 4.8): rounded rectangles for the body and the cab
/// (white, a 1.6 px opaque outline around a 22 % fill), a wheel and the center of gravity symbol. Edges are anti-aliased
/// by the pixel's coverage.
/// </summary>
internal static class DrawnSprites
{
    public const double OutlineWidth = 1.6;
    public const double Fill = 0.22;
    public const int BodyRadius = 10;
    public const int CabRadius = 5;
    public const int RoundSize = 64;

    // Two pixels between the corners give the nine-slice a center to stretch.
    private const int SliceCenter = 2;
    private const double WheelRimShare = 0.9;
    private const double WheelHubShare = 0.5;
    private const double CogRingShare = 0.84;
    private const double CogDarkRingShare = 0.76;
    private const double Light = 0.95;
    private const double Rim = 0.82;
    private const double Dark = 0.12;
    private const double Hub = 0.55;

    public static SpritePixels Of(DrawnSprite sprite) => sprite switch
    {
        DrawnSprite.Body => Rounded(BodyRadius, openBottom: false),
        DrawnSprite.Cab => Rounded(CabRadius, openBottom: true),
        DrawnSprite.Wheel => Round(Wheel),
        DrawnSprite.Cog => Round(Cog),
        _ => throw new ArgumentOutOfRangeException(nameof(sprite), sprite, "No pixels for this sprite"),
    };

    // A rounded rectangle by its signed distance: an open bottom lets the lower half run on downwards, so its sides go on
    // to the bottom row and it has no bottom edge.
    private static SpritePixels Rounded(int radius, bool openBottom)
    {
        int border = radius + 2;
        int size = 2 * border + SliceCenter;
        double half = size / 2.0;
        double straight = half - radius;
        var pixels = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                double dx = Math.Abs(x + 0.5 - half) - straight;
                double dy = openBottom && y + 0.5 < half ? double.NegativeInfinity : Math.Abs(y + 0.5 - half) - straight;
                double outside = Math.Sqrt(Square(Math.Max(dx, 0)) + Square(Math.Max(dy, 0))) + Math.Min(Math.Max(dx, dy), 0) - radius;
                double outline = Coverage(outside + OutlineWidth);
                Set(pixels, size, x, y, 1, Coverage(-outside) * (Fill + (1 - Fill) * outline));
            }
        }

        return new SpritePixels(size, border, pixels);
    }

    private static SpritePixels Round(Func<double, double, double, double> grey)
    {
        double half = RoundSize / 2.0;
        var pixels = new byte[RoundSize * RoundSize * 4];
        for (int y = 0; y < RoundSize; y++)
        {
            for (int x = 0; x < RoundSize; x++)
            {
                double dx = x + 0.5 - half;
                double dy = y + 0.5 - half;
                double share = Math.Sqrt(dx * dx + dy * dy) / half;
                Set(pixels, RoundSize, x, y, grey(share, dx, dy), Coverage(half * (1 - share)));
            }
        }

        return new SpritePixels(RoundSize, 0, pixels);
    }

    /// <summary>A light rim, a dark tire, a grey hub.</summary>
    private static double Wheel(double share, double dx, double dy) => share switch
    {
        > WheelRimShare => Rim,
        > WheelHubShare => Dark,
        _ => Hub,
    };

    /// <summary>A light ring, a thin dark ring, then quarters: top-right and bottom-left dark, the other two light.</summary>
    private static double Cog(double share, double dx, double dy) => share switch
    {
        > CogRingShare => Light,
        > CogDarkRingShare => Dark,
        _ => dx * dy > 0 ? Dark : Light,
    };

    // The share of a pixel inside an edge, from its center's distance inside it: a pixel half out is half covered.
    private static double Coverage(double inside) => Math.Clamp(inside + 0.5, 0, 1);

    private static double Square(double value) => value * value;

    private static void Set(byte[] pixels, int size, int x, int y, double grey, double alpha)
    {
        int index = (y * size + x) * 4;
        byte level = Byte(grey);
        pixels[index] = level;
        pixels[index + 1] = level;
        pixels[index + 2] = level;
        pixels[index + 3] = Byte(alpha);
    }

    private static byte Byte(double channel) => (byte)Math.Round(Math.Clamp(channel, 0, 1) * 255, MidpointRounding.AwayFromZero);
}
