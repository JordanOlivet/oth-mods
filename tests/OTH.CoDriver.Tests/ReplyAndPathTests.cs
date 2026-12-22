using System;
using System.Collections.Generic;
using OTH.CoDriver.Core;
using OTH.Shared;
using Xunit;

namespace OTH.CoDriver.Tests;

public class ReplyAndPathTests
{
    private static readonly Dictionary<string, object?> State = new()
    {
        ["scene"] = "Main Menu",
        ["fps"] = 59.5,
        ["frame"] = 1200,
        ["missing"] = null,
        ["nan"] = double.NaN,
        ["merchant"] = new Dictionary<string, object?> { ["open"] = true, ["subMenu"] = "SelectVehicle" },
        ["Card.Header"] = new Dictionary<string, object?> { ["PI"] = "512" },
        ["Card"] = new Dictionary<string, object?> { ["Header"] = "shorter key" },
        ["list"] = new List<object?> { 1, 2 },
    };

    private static WaitCondition Parse(params string[] words) => WaitCondition.Parse(words);

    [Fact]
    public void ParsesACommandLine()
    {
        Command? command = Command.Parse("a.cmd", 3, "  wait   until merchant.open  true ");

        Assert.NotNull(command);
        Assert.Equal("wait until merchant.open true", command.Text);
        Assert.Equal("wait", command.Verb);
        Assert.Equal("until|merchant.open|true", string.Join('|', command.Words));
        Assert.Equal(3, command.Line);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("# a comment")]
    [InlineData("  #state")]
    public void SkipsBlankLinesAndComments(string line)
    {
        Assert.Null(Command.Parse("a.cmd", 1, line));
    }

    [Fact]
    public void WritesAReplyInTheChannelsOrder()
    {
        Command command = Command.Parse("t.cmd", 2, "state")!;
        var fields = new Dictionary<string, object?>
        {
            ["scene"] = "Garage",
            ["fps"] = double.NaN,
            ["rect"] = new Dictionary<string, object?> { ["x"] = 1, ["y"] = 2.5f },
            ["texts"] = new List<object?> { "a", null, true },
        };

        string line = Reply.Success(fields).ToJsonLine(command);

        Assert.Equal(
            "{\"file\":\"t.cmd\",\"line\":2,\"cmd\":\"state\",\"ok\":true,\"scene\":\"Garage\",\"fps\":null,"
            + "\"rect\":{\"x\":1,\"y\":2.5},\"texts\":[\"a\",null,true]}",
            line);
    }

    [Fact]
    public void WritesTheErrorOfAFailedReplyLast()
    {
        Command command = Command.Parse("t.cmd", 1, "nope")!;

        string line = Reply.Failure("unknown \"nope\"").ToJsonLine(command);

        Assert.Equal("{\"file\":\"t.cmd\",\"line\":1,\"cmd\":\"nope\",\"ok\":false,\"error\":\"unknown \\u0022nope\\u0022\"}", line);
    }

    [Theory]
    [InlineData("scene", "Main Menu", true)]
    [InlineData("scene", "Main  Menu", true)]
    [InlineData("scene", "main menu", false)]
    [InlineData("fps", "59.50", true)]
    [InlineData("frame", "1.2E3", true)]
    [InlineData("frame", "1201", false)]
    [InlineData("missing", "null", true)]
    [InlineData("nan", "null", true)]
    [InlineData("merchant.open", "true", true)]
    [InlineData("merchant.subMenu", "SelectVehicle", true)]
    [InlineData("merchant.garage", "absent", true)]
    [InlineData("nowhere.at.all", "absent", true)]
    [InlineData("scene.deeper", "absent", true)]
    [InlineData("Card.Header.PI", "512.0", true)]
    public void ComparesByRehearsalsRules(string path, string expected, bool matches)
    {
        Assert.Equal(matches, StatePath.Matches(State, path, expected, out _));
    }

    [Fact]
    public void GivesTheValueItHad()
    {
        StatePath.Matches(State, "merchant.subMenu", "Tools", out string actual);

        Assert.Equal("SelectVehicle", actual);
    }

    [Fact]
    public void LetsTheLongestKeyWinWithoutGoingBack()
    {
        Assert.True(StatePath.TryFind(State, "Card.Header.PI", out object? value));
        Assert.Equal("512", value);
        Assert.False(StatePath.TryFind(State, "Card.Header.Other", out _));
    }

    [Theory]
    [InlineData("merchant")]
    [InlineData("list")]
    public void RefusesToWaitOnAMapOrAList(string path)
    {
        Assert.Throws<ArgumentException>(() => StatePath.Matches(State, path, "x", out _));
    }

    [Fact]
    public void ParsesAWaitWithItsDefaultTimeout()
    {
        WaitCondition condition = Parse("until", "merchant.open", "true");

        Assert.Equal(new WaitCondition(Runner.DefaultWaitTimeoutSeconds, "merchant.open", "true", null, null), condition);
    }

    [Fact]
    public void ReadsAFirstNumberAsTheTimeoutWhenAPathAndAValueFollow()
    {
        WaitCondition withTimeout = Parse("until", "30", "scene", "Main", "Menu");
        WaitCondition numberValue = Parse("until", "frame", "30");

        Assert.Equal(new WaitCondition(30, "scene", "Main Menu", null, null), withTimeout);
        Assert.Equal(new WaitCondition(Runner.DefaultWaitTimeoutSeconds, "frame", "30", null, null), numberValue);
    }

    [Fact]
    public void SplitsAUiPathAtItsLastDot()
    {
        WaitCondition condition = Parse("until", "ui.OTH.GarageStatistics.Card.active", "true");

        Assert.Equal("OTH.GarageStatistics.Card", condition.UiObject);
        Assert.Equal("active", condition.UiField);
    }

    [Theory]
    [InlineData("until", "path")]
    [InlineData("until", "0", "scene", "x")]
    [InlineData("until", "ui.text", "x")]
    public void RefusesAWrongWait(params string[] words)
    {
        Assert.Throws<ArgumentException>(() => Parse(words));
    }

    [Fact]
    public void MeasuresTheFrameRateOverAWholeSecond()
    {
        var rate = new FrameRate();
        for (int frame = 0; frame < 59; frame++)
        {
            rate.AddFrame(1.0 / 60);
        }
        Assert.Equal(0, rate.PerSecond);

        rate.AddFrame(1.0 / 60);

        Assert.Equal(60, rate.PerSecond, 6);
    }

    [Fact]
    public void SummarizesTheUpdateCostThenStartsANewWindow()
    {
        var cost = new UpdateCost();
        cost.Add(0.5);
        cost.Add(1.5);
        cost.Add(0.25);

        Assert.Equal("3 frames, mean 0.750 ms, worst 1.500 ms", cost.Summarize());
        Assert.Equal("0 frames, mean 0.000 ms, worst 0.000 ms", cost.Summarize());
    }
}
