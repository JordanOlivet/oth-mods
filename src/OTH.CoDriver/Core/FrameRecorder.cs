using System.Collections.Generic;

namespace OTH.CoDriver.Core;

/// <summary>Keeps the time of every frame between a start and a stop, for the slowest ones no average shows.</summary>
internal sealed class FrameRecorder
{
    // Two minutes at 240 frames per second: the list does not grow, and copy itself, during a usual recording.
    private const int UsualFrames = 28800;

    private List<double>? milliseconds;

    public void Start() => milliseconds = new List<double>(UsualFrames);

    public void AddFrame(double deltaSeconds) => milliseconds?.Add(deltaSeconds * 1000);

    /// <summary>The times recorded, in milliseconds and in order; empty when no recording runs.</summary>
    public IReadOnlyList<double> Stop()
    {
        IReadOnlyList<double> recorded = milliseconds ?? new List<double>();
        milliseconds = null;
        return recorded;
    }
}
