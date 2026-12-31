using System;
using System.Collections.Generic;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// A car's side view found in its icon, in the icon's pixels from the bottom-left corner: what the picture fills, and
/// where its two wheels touch the ground. The game draws every car with its front on the right.
/// </summary>
internal sealed record Silhouette(int Width, int Height, int Left, int Right, int Bottom, int Top, double RearAxleX, double FrontAxleX)
{
    private const byte Opaque = 128;

    /// <summary>The wheels are looked for this share of the car's height above its lowest pixel, where a tyre is already wide.</summary>
    private const double WheelRowShare = 0.03;

    /// <summary>A gap in a wheel narrower than this share of the car's length does not cut it in two.</summary>
    private const double SameWheelShare = 0.03;

    private const double MinWheelbaseShare = 0.35;

    /// <summary>
    /// Finds the car in an icon's alpha, rows from the bottom up; null when its lowest pixels are not two wheels a
    /// believable distance apart.
    /// </summary>
    public static Silhouette? Find(IReadOnlyList<byte> alpha, int width, int height)
    {
        int left = width, right = 0, bottom = height, top = 0;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                if (alpha[y * width + x] >= Opaque)
                {
                    left = Math.Min(left, x);
                    right = Math.Max(right, x + 1);
                    bottom = Math.Min(bottom, y);
                    top = Math.Max(top, y + 1);
                }
            }
        }

        if (right <= left)
        {
            return null;
        }

        int length = right - left;
        int row = bottom + (int)Math.Ceiling(WheelRowShare * (top - bottom));
        var wheels = new List<(int Start, int End)>();
        for (int x = left; x < right; x++)
        {
            if (row >= height || alpha[row * width + x] < Opaque)
            {
                continue;
            }

            if (wheels.Count > 0 && x - wheels[^1].End <= SameWheelShare * length)
            {
                wheels[^1] = (wheels[^1].Start, x + 1);
            }
            else
            {
                wheels.Add((x, x + 1));
            }
        }

        if (wheels.Count != 2)
        {
            return null;
        }

        double rear = (wheels[0].Start + wheels[0].End) / 2.0;
        double front = (wheels[1].Start + wheels[1].End) / 2.0;
        return front - rear < MinWheelbaseShare * length ? null : new Silhouette(width, height, left, right, bottom, top, rear, front);
    }
}
