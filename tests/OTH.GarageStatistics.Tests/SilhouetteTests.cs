using System;
using System.Linq;
using OTH.GarageStatistics.Core;
using Xunit;

namespace OTH.GarageStatistics.Tests;

/// <summary>Finding a car and its wheels in the alpha of small drawn icons, the first line at the top.</summary>
public class SilhouetteTests
{
    private static readonly string[] Car =
    [
        "............",
        "...#####....",
        ".##########.",
        ".##########.",
        "..###..###..",
        "..###..###..",
        "...#....#...",
        "............",
    ];

    private static Silhouette? Find(params string[] rows)
    {
        byte[] alpha = [.. rows.Reverse().SelectMany(row => row.Select(pixel => pixel == '#' ? (byte)255 : pixel == '-' ? (byte)100 : (byte)0))];
        return Silhouette.Find(alpha, rows[0].Length, rows.Length);
    }

    [Fact]
    public void FindsWhatTheCarFillsAndItsTwoAxles() =>
        Assert.Equal(new Silhouette(12, 8, 1, 11, 1, 7, 3.5, 8.5), Find(Car));

    [Fact]
    public void IgnoresPixelsMoreTransparentThanNot() =>
        Assert.Equal(Find(Car), Find([.. Car.Select((row, index) => index == 7 ? "------------" : row)]));

    [Fact]
    public void GivesNothingForAnEmptyIcon() => Assert.Null(Find("....", "...."));

    [Fact]
    public void GivesNothingWhenTheLowestPixelsAreNotTwoWheels()
    {
        Assert.Null(Find(Car.Select(row => row.Replace("..###..###..", "..########..", StringComparison.Ordinal)).ToArray()));
        Assert.Null(Find("############", "############", "#.....#....#", "#.....#....#"));
    }

    [Fact]
    public void GivesNothingForWheelsTooCloseToBeACars() => Assert.Null(Find("############", "############", "###.###.....", "###.###....."));
}
