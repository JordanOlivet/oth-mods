using System;

namespace OTH.GarageStatistics.Core;

/// <summary>The five 0..100 bars of the card, with the performance index and class they give (spec 6.10).</summary>
internal readonly record struct PerformanceBars(int TopSpeed, int Acceleration, int Climbing, int Handling, int Offroad)
{
    /// <summary>100 for a car with every bar at 0, 1000 with every bar full.</summary>
    public int PerformanceIndex
    {
        get
        {
            // Decimal, so a weighted sum that lands on .5 rounds the same on every machine.
            decimal weighted = 0.15m * TopSpeed + 0.25m * Acceleration + 0.25m * Climbing + 0.15m * Handling + 0.20m * Offroad;
            return (int)Math.Round(100 + 9 * weighted, MidpointRounding.AwayFromZero);
        }
    }

    public char ClassLetter => ClassOf(PerformanceIndex);

    public static char ClassOf(int performanceIndex) => performanceIndex switch
    {
        >= 760 => 'S',
        >= 650 => 'A',
        >= 580 => 'B',
        >= 500 => 'C',
        _ => 'D',
    };
}
