using System.Globalization;

namespace OTH.CoDriver.Core;

/// <summary>
/// The time a mod's per-frame <c>Update</c> takes, over a window of frames: its mean and its worst, the
/// measure of the hot path in <c>CLAUDE.md</c>.
/// </summary>
internal sealed class UpdateCost
{
    private double totalMilliseconds;

    public int Frames { get; private set; }

    public double WorstMilliseconds { get; private set; }

    public double MeanMilliseconds => Frames == 0 ? 0 : totalMilliseconds / Frames;

    public void Add(double milliseconds)
    {
        Frames++;
        totalMilliseconds += milliseconds;
        if (milliseconds > WorstMilliseconds)
        {
            WorstMilliseconds = milliseconds;
        }
    }

    /// <summary>The window as a log line's end, "N frames, mean X ms, worst Y ms", then a new window.</summary>
    public string Summarize()
    {
        string summary = string.Format(
            CultureInfo.InvariantCulture,
            "{0} frames, mean {1:0.000} ms, worst {2:0.000} ms",
            Frames,
            MeanMilliseconds,
            WorstMilliseconds);
        Frames = 0;
        totalMilliseconds = 0;
        WorstMilliseconds = 0;
        return summary;
    }
}
