using System;

namespace OTH.PerformanceTuning.Core;

/// <summary>
/// A check run once a second that may fail: tried again at the next run, given up after several failures in a row. The
/// work is told when the run before it failed, since what it wrote then may not have been sent to the graphics card.
/// </summary>
internal sealed class RetriedCheck(string name, Action<bool> work, Action<string> warn)
{
    // A map half loaded can fail a check once; a game update fails it each time.
    public const int FailuresAllowed = 5;

    private int failures;

    public void Run()
    {
        if (failures >= FailuresAllowed)
        {
            return;
        }
        try
        {
            work(failures > 0);
            failures = 0;
        }
        catch (Exception exception)
        {
            failures++;
            warn(failures < FailuresAllowed
                ? $"{name}: failed, tried again at the next check: {exception.Message}"
                : $"{name}: given up for this session, what was already lowered stays so until the game restarts: {exception}");
        }
    }
}
