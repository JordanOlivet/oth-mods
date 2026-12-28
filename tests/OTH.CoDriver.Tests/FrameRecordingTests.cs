using System.IO;
using System.Linq;
using OTH.CoDriver.Core;
using Xunit;

namespace OTH.CoDriver.Tests;

public class FrameRecordingTests
{
    private readonly FakeProbe probe = new();
    private readonly Runner runner;

    public FrameRecordingTests()
    {
        runner = new Runner(probe, "shots");
    }

    [Fact]
    public void RecordsTheFramesForTheSecondsGiven()
    {
        runner.Enqueue("a.cmd", ["frames flyby 60"]);

        Assert.Empty(runner.Tick(0));
        Assert.True(probe.FramesStarted);
        Assert.Empty(runner.Tick(59.9));
        Assert.Null(probe.FramesWrittenTo);

        Assert.True(runner.Tick(60).Single().Reply.Ok);
        Assert.Equal(Path.Combine("shots", "flyby.frames.txt"), probe.FramesWrittenTo);
    }

    [Theory]
    [InlineData("frames flyby 0")]
    [InlineData("frames flyby long")]
    [InlineData("frames ../flyby 60")]
    [InlineData("frames flyby")]
    public void RefusesARecordingWithoutAFileNameAndADuration(string line)
    {
        runner.Enqueue("a.cmd", [line]);

        Assert.False(runner.Tick(0).Single().Reply.Ok);
        Assert.False(probe.FramesStarted);
    }

    [Fact]
    public void KeepsOnlyTheFramesBetweenTheStartAndTheStop()
    {
        var recorder = new FrameRecorder();
        recorder.AddFrame(1);
        recorder.Start();
        recorder.AddFrame(0.008);
        recorder.AddFrame(0.05);

        Assert.Equal([8, 50], recorder.Stop());

        recorder.AddFrame(1);
        Assert.Empty(recorder.Stop());
    }
}
