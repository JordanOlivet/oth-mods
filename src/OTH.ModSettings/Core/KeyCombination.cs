using System;
using System.Collections.Generic;
using System.Linq;

namespace OTH.ModSettings.Core;

/// <summary>
/// A keyboard key with its modifiers, as the mods write it: a name of Unity's <c>Key</c> enumeration, after
/// "Ctrl+", "Shift+" or "Alt+" in the mods that understand them.
/// </summary>
internal sealed record KeyCombination(bool Ctrl, bool Shift, bool Alt, string Key)
{
    private static readonly HashSet<string> Names = new(
        [
            "Space", "Enter", "Tab", "Backquote", "Quote", "Semicolon", "Comma", "Period", "Slash", "Backslash",
            "LeftBracket", "RightBracket", "Minus", "Equals", "LeftShift", "RightShift", "LeftAlt", "RightAlt", "LeftCtrl",
            "RightCtrl", "LeftMeta", "RightMeta", "ContextMenu", "Escape", "LeftArrow", "RightArrow", "UpArrow",
            "DownArrow", "Backspace", "PageDown", "PageUp", "Home", "End", "Insert", "Delete", "CapsLock", "NumLock",
            "PrintScreen", "ScrollLock", "Pause", "NumpadEnter", "NumpadDivide", "NumpadMultiply", "NumpadPlus",
            "NumpadMinus", "NumpadPeriod", "NumpadEquals", "OEM1", "OEM2", "OEM3", "OEM4", "OEM5",
            .. Enumerable.Range('A', 26).Select(letter => ((char)letter).ToString()),
            .. Enumerable.Range(0, 10).SelectMany(digit => new[] { $"Digit{digit}", $"Numpad{digit}" }),
            .. Enumerable.Range(1, 24).Select(number => $"F{number}"),
        ],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>The keys a setting can name.</summary>
    public static IEnumerable<string> KeyNames => Names;

    public bool HasModifier => Ctrl || Shift || Alt;

    /// <summary>The combination a setting's text names; null for an empty text, "None" or a text that names no key.</summary>
    public static KeyCombination? Parse(string? text)
    {
        string[] words = (text ?? "").Split('+').Select(word => word.Trim()).ToArray();
        string key = words[^1];
        if (!Names.TryGetValue(key, out string? name))
        {
            return null;
        }

        bool ctrl = false, shift = false, alt = false;
        foreach (string modifier in words[..^1])
        {
            switch (modifier.ToUpperInvariant())
            {
                case "CTRL" or "CONTROL":
                    ctrl = true;
                    break;
                case "SHIFT":
                    shift = true;
                    break;
                case "ALT":
                    alt = true;
                    break;
                default:
                    return null;
            }
        }

        return new KeyCombination(ctrl, shift, alt, name);
    }

    /// <summary>The text a mod reads.</summary>
    public override string ToString() =>
        (Ctrl ? "Ctrl+" : "") + (Shift ? "Shift+" : "") + (Alt ? "Alt+" : "") + Key;
}

/// <summary>
/// A use of a key: by a mod's setting or by an action of the game. One that knows a single key only fires whatever the
/// modifiers held with it. A pad button is named in <paramref name="Keys"/> as Unity's <c>Gamepad</c> names it: no key has such a name.
/// </summary>
internal sealed record KeyUse(string Owner, string Action, KeyCombination Keys, bool IgnoresModifiers, KeyPlaces Places = KeyPlaces.Everywhere)
{
    /// <summary>Whether they fire on the same screen.</summary>
    public bool SharesAPlace(KeyUse other) => (Places & other.Places) != KeyPlaces.None;

    /// <summary>Whether one press fires both, on whichever screens.</summary>
    public bool Meets(KeyUse other) =>
        Keys.Key == other.Keys.Key && (Keys == other.Keys || (IgnoresModifiers && !Keys.HasModifier) || (other.IgnoresModifiers && !other.Keys.HasModifier));
}
