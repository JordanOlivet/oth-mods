namespace OTH.CoDriver.Core;

/// <summary>Frames per second over the last whole second of frames.</summary>
internal sealed class FrameRate
{
    private int frames;
    private double seconds;

    /// <summary>The rate of the last whole second, 0 until one has passed.</summary>
    public double PerSecond { get; private set; }

    public void AddFrame(double deltaSeconds)
    {
        frames++;
        seconds += deltaSeconds;
        if (seconds >= 1)
        {
            PerSecond = frames / seconds;
            frames = 0;
            seconds = 0;
        }
    }
}
