using System;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// Runs the mod's hooks and ticks so that the first unexpected exception switches the whole mod off for the session,
/// with one warning, instead of reaching the game's call (spec 8.4, F15). <c>onDisabled</c> takes the card down.
/// </summary>
internal sealed class ModGuard(string modName, Action<string> warn, Action onDisabled)
{
    public bool Disabled { get; private set; }

    /// <summary>Runs the action unless the mod is off; an exception turns it off and is logged with its place.</summary>
    public void Run(string where, Action action)
    {
        if (Disabled)
        {
            return;
        }

        try
        {
            action();
        }
        catch (Exception exception)
        {
            Disabled = true;
            warn($"{modName} disabled after error in {where}: {exception}");
            TakeDown();
        }
    }

    // Taking the card down runs inside the catch: an exception from it would reach the game's call the guard protects.
    private void TakeDown()
    {
        try
        {
            onDisabled();
        }
        catch (Exception exception)
        {
            warn($"{modName} could not take the card down after that error: {exception}");
        }
    }
}
