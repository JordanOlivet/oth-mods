using System;

namespace OTH.PerformanceTuning.Core;

/// <summary>
/// One value of the game held at a limit: lowered when it is above, never raised, and given back when the limit goes.
/// It remembers the game's own value, and takes any value it did not write itself for a new one of the game.
/// </summary>
internal sealed class LoweredValue
{
    /// <summary>The limit that lowers nothing.</summary>
    public const float NoLimit = float.PositiveInfinity;

    // Under what a setting or the game can tell apart, above what a float loses on the way.
    private const float Same = 0.001f;

    private float? written;

    /// <summary>The game's own value, once <see cref="Next"/> has seen one.</summary>
    public float Game { get; private set; }

    /// <summary>What to write in place of <paramref name="current"/> for that limit, or null when it is right as it is.</summary>
    public float? Next(float current, float limit)
    {
        if (written == null || Math.Abs(current - written.Value) > Same)
        {
            Game = current;
        }
        float wanted = Math.Min(Game, limit);
        written = wanted;
        return Math.Abs(wanted - current) > Same ? wanted : null;
    }
}
