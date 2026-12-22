using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

/// <summary>
/// What is held down on one device while the panel keeps its input for itself. Each report of the device is kept from the
/// game and the mods, but the one that says everything is up: they must not believe a key still held.
/// </summary>
internal sealed class HeldControls(IEnumerable<string> heldAtStart)
{
    private HashSet<string> held = [.. heldAtStart];

    /// <summary>The device can be given back: nothing is held that the game would see as a new press.</summary>
    public bool Released => held.Count == 0;

    public bool IsHeld(string control) => held.Contains(control);

    /// <summary>Takes the controls a report says are down: the ones newly pressed, and whether to keep the report.</summary>
    public (IReadOnlyList<string> Pressed, bool Keep) Report(IEnumerable<string> down)
    {
        HashSet<string> now = [.. down];
        List<string> pressed = [.. now.Where(control => !held.Contains(control))];
        held = now;
        return (pressed, now.Count > 0);
    }
}
