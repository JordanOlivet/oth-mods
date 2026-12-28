using System;

namespace OTH.PerformanceTuning.Core;

/// <summary>The share of the display, on each side, the upscaler starts from.</summary>
internal static class InternalResolution
{
    /// <summary>Under half of the display the picture loses too much, and Performance is there already.</summary>
    public const float Floor = 0.5f;

    // Native anti-aliasing has a factor of 1: the player asked for every pixel.
    private const float NativeFactor = 1.05f;

    /// <summary>
    /// The share for an upscaling mode that divides each side by <paramref name="modeFactor"/> (1.7 for Balanced) and
    /// the player's setting, or null when the mode's own share stands. It comes from the mode, never from the value in
    /// place: the game can call twice for one camera, and the setting must not apply twice.
    /// </summary>
    public static float? Share(float modeFactor, float setting)
    {
        if (setting >= 1 || modeFactor < NativeFactor || 1 / modeFactor <= Floor)
        {
            return null;
        }
        return Math.Max(Floor, setting / modeFactor);
    }
}
