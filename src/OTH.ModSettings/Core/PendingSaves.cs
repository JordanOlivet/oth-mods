using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

/// <summary>
/// The settings files changed and not written yet: each is written once its last change is a second old, so a value held
/// on a direction does not write its file at every step, and all are when the panel closes. A file that could not be written, locked by another program,
/// is tried again then, and when the game quits.
/// </summary>
internal sealed class PendingSaves(Action<string, Exception> onFailure)
{
    public const double DelaySeconds = 1;

    private readonly Dictionary<ISettingsFile, double> due = [];

    public void Changed(ISettingsFile file, double nowSeconds) => due[file] = nowSeconds + DelaySeconds;

    public void Tick(double nowSeconds)
    {
        if (due.Count > 0)
        {
            Write(file => due[file] <= nowSeconds);
        }
    }

    public void Flush() => Write(_ => true);

    private void Write(Func<ISettingsFile, bool> isDue)
    {
        foreach (ISettingsFile file in due.Keys.Where(isDue).ToList())
        {
            due.Remove(file);
            try
            {
                file.Save();
            }
            catch (Exception exception) when (exception is System.IO.IOException or UnauthorizedAccessException)
            {
                // The value is applied and stays so until the game quits; only the file misses it.
                onFailure(file.Name, exception);
                due[file] = double.PositiveInfinity;
            }
        }
    }
}
