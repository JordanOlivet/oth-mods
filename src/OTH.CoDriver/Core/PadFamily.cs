using System;

namespace OTH.CoDriver.Core;

/// <summary>
/// The pads the <c>pad device</c> command plays, by the family a game's hints know them by, and the Input System
/// layout of each: the game tells the families apart by the device's type (ADR-017).
/// </summary>
internal static class PadFamily
{
    /// <summary>The layout of the pad the first <c>pad</c> press adds when no <c>pad device</c> came before.</summary>
    public const string DefaultLayout = "XInputControllerWindows";

    public static string LayoutOf(string family)
    {
        if (family.Equals("xbox", StringComparison.OrdinalIgnoreCase))
        {
            return DefaultLayout;
        }
        if (family.Equals("playstation", StringComparison.OrdinalIgnoreCase))
        {
            return "DualShock4GamepadHID";
        }
        throw new ArgumentException($"a pad is xbox or playstation, not {family}");
    }
}
