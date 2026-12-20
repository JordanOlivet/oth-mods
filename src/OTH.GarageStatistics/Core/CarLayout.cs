using System;
using System.Collections.Generic;

namespace OTH.GarageStatistics.Core;

/// <summary>A point in the car's local frame: x sideways, y up, z forward, in metres.</summary>
internal readonly record struct LocalPoint(double X, double Y, double Z);

/// <summary>
/// The drivetrain and geometry rules of spec 6.3 and 6.4 that need no game object: the range ratios, the drive kind,
/// and where the axles, the ground and the center of gravity sit.
/// </summary>
internal static class CarLayout
{
    private const double RangeRatioTolerance = 0.0001;
    private const double MaxContactDistanceM = 6;
    private const double MaxContactSpreadM = 0.15;

    /// <summary>The high range ratio when the transfer case gives one, else the fallback (1 for a stock car).</summary>
    public static double HighRange(double highGearsRatio, double fallback) => highGearsRatio > 0 ? highGearsRatio : fallback;

    /// <summary>The low range ratio, null when the car has none: absent, or no different from the high range.</summary>
    public static double? LowRange(double lowGearsRatio, double highRange) =>
        lowGearsRatio > 0 && Math.Abs(lowGearsRatio - highRange) > RangeRatioTolerance ? lowGearsRatio : null;

    /// <summary>One driven axle is a 4x2; with more, a part-time 4x4 unless a center differential lets the axles turn apart.</summary>
    public static DriveKind Drive(bool drivesSeveralAxles, DifferentialKind centerDifferential)
    {
        if (!drivesSeveralAxles)
        {
            return DriveKind.TwoWheel;
        }

        return centerDifferential is DifferentialKind.None or DifferentialKind.Locked
            ? DriveKind.FourWheelPartTime
            : DriveKind.FourWheelFullTime;
    }

    /// <summary>The axles from the mount points of their wheels, axle 0 then axle 1.</summary>
    public static AxleLayout Axles(LocalPoint axle0Left, LocalPoint axle0Right, LocalPoint axle1Left, LocalPoint axle1Right)
    {
        double axle0Z = (axle0Left.Z + axle0Right.Z) / 2;
        double axle1Z = (axle1Left.Z + axle1Right.Z) / 2;
        return new AxleLayout(
            WheelbaseM: Math.Abs(axle0Z - axle1Z),
            TrackWidthM: Math.Abs(axle0Right.X - axle0Left.X),
            RearAxleZ: Math.Min(axle0Z, axle1Z),
            MeanMountHeightY: (axle0Left.Y + axle0Right.Y + axle1Left.Y + axle1Right.Y) / 4);
    }

    /// <summary>The lowest y among the corners of the given boxes; null when there is none.</summary>
    public static double? LowestY(IEnumerable<LocalPoint> corners)
    {
        double? lowest = null;
        foreach (LocalPoint corner in corners)
        {
            if (lowest is not { } low || corner.Y < low)
            {
                lowest = corner.Y;
            }
        }

        return lowest;
    }

    /// <summary>
    /// The ground under the live car from its wheels' contact points (spec 6.4): the mean height of the grounded ones
    /// within 6 m of the root, when at least two agree within 0.15 m; null otherwise, and the caller falls back.
    /// </summary>
    public static double? ContactGroundY(IEnumerable<(bool Grounded, LocalPoint Point)> contacts)
    {
        var heights = new List<double>();
        foreach ((bool grounded, LocalPoint point) in contacts)
        {
            double distance = Math.Sqrt(point.X * point.X + point.Y * point.Y + point.Z * point.Z);
            if (grounded && distance <= MaxContactDistanceM)
            {
                heights.Add(point.Y);
            }
        }

        if (heights.Count < 2)
        {
            return null;
        }

        double min = double.PositiveInfinity, max = double.NegativeInfinity, sum = 0;
        foreach (double height in heights)
        {
            min = Math.Min(min, height);
            max = Math.Max(max, height);
            sum += height;
        }

        return max - min <= MaxContactSpreadM ? sum / heights.Count : null;
    }

    /// <summary>The body's bottom from the car's collider bounds, as the catalog gives them; null when their height is not positive.</summary>
    public static double? BottomFromBounds(double boundsCenterY, double boundsSizeY) =>
        boundsSizeY > 0 ? boundsCenterY - boundsSizeY / 2 : null;
}

/// <summary>Where the axles are, from their wheels' mount points.</summary>
internal readonly record struct AxleLayout(double WheelbaseM, double TrackWidthM, double RearAxleZ, double MeanMountHeightY)
{
    /// <summary>The ground under a car at rest: the wheels' mount points one radius up.</summary>
    public double GroundY(double wheelRadiusM) => MeanMountHeightY - wheelRadiusM;
}
