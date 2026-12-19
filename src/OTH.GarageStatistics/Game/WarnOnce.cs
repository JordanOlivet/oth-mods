using System.Collections.Generic;
using BepInEx.Logging;

namespace OTH.GarageStatistics.Game;

/// <summary>Logs each distinct warning once per game session, so a cause met at every rebuild does not flood the log.</summary>
internal sealed class WarnOnce(ManualLogSource log)
{
    private readonly HashSet<string> seen = [];

    public void Warn(string message)
    {
        if (seen.Add(message))
        {
            log.LogWarning(message);
        }
    }

    public void WarnAll(IEnumerable<string> messages)
    {
        foreach (string message in messages)
        {
            Warn(message);
        }
    }
}
