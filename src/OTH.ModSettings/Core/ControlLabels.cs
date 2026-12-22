using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

/// <summary>How keys and pad buttons are named to the player, whatever the mods write in their settings.</summary>
internal sealed class ControlLabels(Func<string, string?>? layoutName = null, bool playStation = false)
{
    // Unity names a key by its place on a US keyboard: only the player's layout says what is printed on it.
    private static readonly Dictionary<string, (string English, string French)> Keys = new(StringComparer.Ordinal)
    {
        ["Space"] = ("Space", "Espace"),
        ["Enter"] = ("Enter", "Entrée"),
        ["Escape"] = ("Esc", "Échap"),
        ["Backspace"] = ("Backspace", "Retour arr."),
        ["Delete"] = ("Del", "Suppr"),
        ["Insert"] = ("Insert", "Inser"),
        ["End"] = ("End", "Fin"),
        ["PageUp"] = ("Page Up", "Page préc."),
        ["PageDown"] = ("Page Down", "Page suiv."),
        ["UpArrow"] = ("Up", "Haut"),
        ["DownArrow"] = ("Down", "Bas"),
        ["LeftArrow"] = ("Left", "Gauche"),
        ["RightArrow"] = ("Right", "Droite"),
        ["CapsLock"] = ("Caps Lock", "Verr. maj."),
        ["LeftShift"] = ("Left Shift", "Maj gauche"),
        ["RightShift"] = ("Right Shift", "Maj droite"),
        ["LeftCtrl"] = ("Left Ctrl", "Ctrl gauche"),
        ["RightCtrl"] = ("Right Ctrl", "Ctrl droite"),
        ["LeftAlt"] = ("Left Alt", "Alt gauche"),
        ["RightAlt"] = ("Right Alt", "Alt droite"),
    };

    private static readonly (string Name, string Alias, string Xbox, string PlayStation)[] Buttons =
    [
        ("buttonSouth", "A", "A", "Cross"),
        ("buttonEast", "B", "B", "Circle"),
        ("buttonWest", "X", "X", "Square"),
        ("buttonNorth", "Y", "Y", "Triangle"),
        ("leftShoulder", "LB", "LB", "L1"),
        ("rightShoulder", "RB", "RB", "R1"),
        ("leftTrigger", "LT", "LT", "L2"),
        ("rightTrigger", "RT", "RT", "R2"),
        ("leftStickButton", "L3", "L3", "L3"),
        ("rightStickButton", "R3", "R3", "R3"),
        ("startButton", "Start", "Menu", "Options"),
        ("selectButton", "Select", "View", "Share"),
        ("dpadUp", "dpadUp", "D-pad ↑", "D-pad ↑"),
        ("dpadDown", "dpadDown", "D-pad ↓", "D-pad ↓"),
        ("dpadLeft", "dpadLeft", "D-pad ←", "D-pad ←"),
        ("dpadRight", "dpadRight", "D-pad →", "D-pad →"),
    ];

    /// <summary>The pad buttons a setting can name: the properties of Unity's <c>Gamepad</c>.</summary>
    public static IEnumerable<string> PadButtons => Buttons.Select(button => button.Name);

    /// <summary>The name in Unity's <c>Gamepad</c> of the button a setting names, by that name or by a pad's; null when none.</summary>
    public static string? ButtonNamed(string? text) => Buttons
        .Where(button => string.Equals(text, button.Name, StringComparison.OrdinalIgnoreCase) || string.Equals(text, button.Alias, StringComparison.OrdinalIgnoreCase))
        .Select(button => button.Name)
        .FirstOrDefault();

    /// <summary>The buttons a binding path of the game names: "&lt;Gamepad&gt;/leftStickPress", "&lt;Gamepad&gt;/dpad".</summary>
    public static IEnumerable<string> ButtonsOfPath(string? path)
    {
        const string Pad = "<Gamepad>/";
        if (path is null || !path.StartsWith(Pad, StringComparison.OrdinalIgnoreCase))
        {
            return [];
        }

        string control = path[Pad.Length..];
        // The layout's own names of a few controls differ from Gamepad's properties.
        return control switch
        {
            "start" => ["startButton"],
            "select" => ["selectButton"],
            "leftStickPress" => ["leftStickButton"],
            "rightStickPress" => ["rightStickButton"],
            "dpad" => ["dpadUp", "dpadDown", "dpadLeft", "dpadRight"],
            _ => ButtonNamed(control.Replace("/", "", StringComparison.Ordinal)) is { } name ? [name] : [],
        };
    }

    public string Of(KeyCombination keys, bool french) =>
        (keys.Ctrl ? "Ctrl+" : "") + (keys.Shift ? (french ? "Maj+" : "Shift+") : "") + (keys.Alt ? "Alt+" : "") + KeyLabel(keys.Key, french);

    /// <summary>A pad button's name on the player's pad; a text that names none stays as it is.</summary>
    public string OfButton(string text)
    {
        string? named = ButtonNamed(text);
        foreach ((string name, _, string xbox, string onPlayStation) in Buttons)
        {
            if (name == named)
            {
                return playStation ? onPlayStation : xbox;
            }
        }

        return text;
    }

    private string KeyLabel(string key, bool french)
    {
        if (Keys.TryGetValue(key, out (string English, string French) named))
        {
            return french ? named.French : named.English;
        }

        if (key.StartsWith("Numpad", StringComparison.Ordinal))
        {
            return "Num " + key["Numpad".Length..];
        }

        if (layoutName?.Invoke(key) is { Length: 1 } printed && !char.IsWhiteSpace(printed[0]) && !char.IsControl(printed[0]))
        {
            return printed.ToUpperInvariant();
        }

        return key.StartsWith("Digit", StringComparison.Ordinal) ? key["Digit".Length..] : key;
    }
}
