using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.GarageStatistics.Core;

/// <summary>
/// The names the settings give the card's keys and pad buttons, and the names the footer shows for them (spec 4.10,
/// 5). Which names the Input System knows is the game layer's to check.
/// </summary>
internal static class ControlNames
{
    private static readonly Dictionary<string, string> PadAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["A"] = "buttonSouth",
        ["B"] = "buttonEast",
        ["X"] = "buttonWest",
        ["Y"] = "buttonNorth",
        ["LB"] = "leftShoulder",
        ["RB"] = "rightShoulder",
        ["LT"] = "leftTrigger",
        ["RT"] = "rightTrigger",
        ["L3"] = "leftStickButton",
        ["R3"] = "rightStickButton",
        ["Start"] = "startButton",
        ["Menu"] = "startButton",
        ["Select"] = "selectButton",
        ["View"] = "selectButton",
    };

    // Each pad control: its name on an Xbox pad, on a PlayStation pad, and its sprite in the game's InputIcons.
    private static readonly Dictionary<string, (string Xbox, string PlayStation, string Icon)> PadControls = new(StringComparer.OrdinalIgnoreCase)
    {
        ["buttonSouth"] = ("A", "Cross", "ButtonSouth"),
        ["buttonEast"] = ("B", "Circle", "ButtonEast"),
        ["buttonWest"] = ("X", "Square", "ButtonWest"),
        ["buttonNorth"] = ("Y", "Triangle", "ButtonNorth"),
        ["leftShoulder"] = ("LB", "L1", "LeftShoulder"),
        ["rightShoulder"] = ("RB", "R1", "RightShoulder"),
        ["leftTrigger"] = ("LT", "L2", "LeftTrigger"),
        ["rightTrigger"] = ("RT", "R2", "RightTrigger"),
        ["leftStickButton"] = ("L3", "L3", "LeftStickPress"),
        ["rightStickButton"] = ("R3", "R3", "RightStickPress"),
        ["startButton"] = ("Menu", "Options", "StartButton"),
        ["selectButton"] = ("View", "Share", "SelectButton"),
        ["dpadUp"] = ("D-pad up", "D-pad up", "DpadUp"),
        ["dpadDown"] = ("D-pad down", "D-pad down", "DpadDown"),
        ["dpadLeft"] = ("D-pad left", "D-pad left", "DpadLeft"),
        ["dpadRight"] = ("D-pad right", "D-pad right", "DpadRight"),
    };

    private static readonly Dictionary<string, string> KeyCaps = new(StringComparer.Ordinal)
    {
        ["Comma"] = ",",
        ["Period"] = ".",
        ["Slash"] = "/",
        ["Backslash"] = "\\",
        ["Semicolon"] = ";",
        ["Quote"] = "'",
        ["Minus"] = "-",
        ["Equals"] = "=",
        ["LeftBracket"] = "[",
        ["RightBracket"] = "]",
        ["Backquote"] = "`",
        ["UpArrow"] = "Up",
        ["DownArrow"] = "Down",
        ["LeftArrow"] = "Left",
        ["RightArrow"] = "Right",
        ["LeftShift"] = "Shift",
        ["RightShift"] = "Shift",
        ["LeftCtrl"] = "Ctrl",
        ["RightCtrl"] = "Ctrl",
        ["LeftAlt"] = "Alt",
        ["RightAlt"] = "Alt",
        ["Escape"] = "Esc",
        ["Backspace"] = "Bksp",
    };

    private const string DigitPrefix = "Digit";
    private const string NumpadPrefix = "Numpad";
    private const double DefaultHoldSeconds = 0.5;
    private const double MinHoldSeconds = 0.2;
    private const double MaxHoldSeconds = 3;

    /// <summary>
    /// The trimmed text of a key setting, or null when it cannot name a key: empty, holding a comma, or a number
    /// (digits and signs only), which <c>Enum.Parse</c> would take as a value.
    /// </summary>
    public static string? KeyCandidate(string? text)
    {
        string trimmed = text?.Trim() ?? "";
        if (trimmed.Length == 0 || trimmed.Contains(',', StringComparison.Ordinal) || trimmed.All(c => char.IsDigit(c) || c is '+' or '-'))
        {
            return null;
        }

        return trimmed;
    }

    /// <summary>The pad control a setting names, through its alias or its control name, any case; null when none.</summary>
    public static string? PadControl(string? text)
    {
        string trimmed = text?.Trim() ?? "";
        if (PadAliases.TryGetValue(trimmed, out string? aliased))
        {
            return aliased;
        }

        return PadControls.Keys.FirstOrDefault(name => string.Equals(name, trimmed, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>A pad control's name on the pad's family, for a key cap without the game's icon.</summary>
    public static string PadButton(string control, bool playStation) =>
        playStation ? PadControls[control].PlayStation : PadControls[control].Xbox;

    /// <summary>The name of a pad control's sprite in the game's <c>InputIcons.GamepadIcons</c>.</summary>
    public static string PadIcon(string control) => PadControls[control].Icon;

    /// <summary>
    /// A key cap's text: the layout's name of the key when it is one printable character, upper-cased; else the
    /// spec's table, "DigitN" as N, "NumpadX" as "Num X", a one-letter name upper-cased, any other name as is.
    /// </summary>
    public static string KeyCap(string keyName, string? displayName)
    {
        if (displayName is { Length: 1 } single && !char.IsControl(single[0]) && !char.IsWhiteSpace(single[0]))
        {
            return single.ToUpperInvariant();
        }

        if (KeyCaps.TryGetValue(keyName, out string? cap))
        {
            return cap;
        }

        if (keyName.StartsWith(DigitPrefix, StringComparison.Ordinal) && keyName.Length > DigitPrefix.Length)
        {
            return keyName[DigitPrefix.Length..];
        }

        if (keyName.StartsWith(NumpadPrefix, StringComparison.Ordinal) && keyName.Length > NumpadPrefix.Length)
        {
            return "Num " + keyName[NumpadPrefix.Length..];
        }

        return keyName.Length == 1 ? keyName.ToUpperInvariant() : keyName;
    }

    /// <summary>The hold time of the settings: clamped to 0.2..3 s; 0.5 s for a value that is not a positive number.</summary>
    public static double HoldSeconds(double value) =>
        double.IsFinite(value) && value > 0 ? Math.Clamp(value, MinHoldSeconds, MaxHoldSeconds) : DefaultHoldSeconds;
}
