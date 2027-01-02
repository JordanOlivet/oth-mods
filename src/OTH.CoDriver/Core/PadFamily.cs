using System;

namespace OTH.CoDriver.Core;

/// <summary>
/// The pads the <c>pad device</c> command plays, by the family a game's hints know them by, and the Input System
/// layout of each: the game tells the families apart by the device's type (ADR-017).
/// </summary>
internal static class PadFamily
{
    /// <summary>
    /// The layout of an Xbox pad, the one the first <c>pad</c> press adds when no <c>pad device</c> came before. The
    /// game's native Linux version does not have the layout a real Xbox pad gets on Windows, only the one it builds on.
    /// </summary>
    public static string XboxLayout(bool windows) => windows ? "XInputControllerWindows" : "XInputController";

    public static string LayoutOf(string family, bool windows)
    {
        if (family.Equals("xbox", StringComparison.OrdinalIgnoreCase))
        {
            return XboxLayout(windows);
        }
        if (family.Equals("playstation", StringComparison.OrdinalIgnoreCase))
        {
            return "DualShock4GamepadHID";
        }
        throw new ArgumentException($"a pad is xbox or playstation, not {family}");
    }
}
