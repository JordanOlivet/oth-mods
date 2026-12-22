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
    public static IReadOnlyDictionary<string, object?> Press(string keyName)
    {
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
        InputStateWriter.Queue(keyboard, (Find(keyboard, keyName), 0f));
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
