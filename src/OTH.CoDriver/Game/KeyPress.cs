using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OTH.CoDriver.Game;

/// <summary>
/// What the <c>key</c> command plays: a keyboard key pressed then released as state events queued in Unity's
/// Input System, so the game's own bindings read it as a player's key, never through the operating system's
/// input (ADR-014).
/// </summary>
internal static class KeyPress
{
    /// <summary>
    /// Whether the keyboard read the last key as down when it was released, as a mod that polls it does; false when its
    /// press was kept from the game (an event marked handled). Null until a key pressed is released.
    /// </summary>
    public static bool? LastHeard { get; private set; }

    public static IReadOnlyDictionary<string, object?> Press(string keyName)
    {
        LastHeard = null;
        Keyboard keyboard = Keyboard.current ?? throw new InvalidOperationException("the game has no keyboard device");
        KeyControl control = Find(keyboard, keyName);
        if (!keyboard.enabled)
        {
            // The Input System drops a disabled device's events: the key would do nothing, silently.
            throw new InvalidOperationException("the keyboard is disabled in the game's input");
        }
        InputStateWriter.Queue(keyboard, (control, 1f));
        return new Dictionary<string, object?> { ["control"] = control.path };
    }

    public static void Release(string keyName)
    {
        Keyboard keyboard = Keyboard.current ?? throw new InvalidOperationException("the game has no keyboard device");
        KeyControl control = Find(keyboard, keyName);
        // Read before the release is queued: the press was applied by an input update since.
        LastHeard = control.isPressed;
        InputStateWriter.Queue(keyboard, (control, 0f));
    }

    /// <summary>Queues each character as a text event of the keyboard, which Unity gives to <c>onTextInput</c>.</summary>
    public static IReadOnlyDictionary<string, object?> Type(string text)
    {
        Keyboard keyboard = Keyboard.current ?? throw new InvalidOperationException("the game has no keyboard device");
        foreach (char character in text)
        {
            // -1: the event takes the current time.
            InputSystem.QueueTextEvent(keyboard, character, -1);
        }
        return new Dictionary<string, object?> { ["characters"] = text.Length };
    }

    private static KeyControl Find(Keyboard keyboard, string keyName)
    {
        if (!Enum.TryParse(keyName, ignoreCase: true, out Key key) || key == Key.None || !Enum.IsDefined(key))
        {
            throw new InvalidOperationException($"no key named {keyName}");
        }
        return keyboard[key];
    }
}
