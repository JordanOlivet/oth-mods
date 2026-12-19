using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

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
        Queue(keyboard, control, 1f);
        return new Dictionary<string, object?> { ["control"] = control.path };
    }

    public static void Release(string keyName)
    {
        Keyboard keyboard = Keyboard.current ?? throw new InvalidOperationException("the game has no keyboard device");
        Queue(keyboard, Find(keyboard, keyName), 0f);
    }

    private static KeyControl Find(Keyboard keyboard, string keyName)
    {
        if (!Enum.TryParse(keyName, ignoreCase: true, out Key key) || key == Key.None || !Enum.IsDefined(key))
        {
            throw new InvalidOperationException($"no key named {keyName}");
        }
        return keyboard[key];
    }

    // A state event holding the keyboard's current state with that one key changed: the other keys keep
    // their state, and the Input System's own code finds and writes the key's bit.
    private static void Queue(Keyboard keyboard, KeyControl control, float value)
    {
        NativeArray<byte> buffer = StateEvent.From(keyboard, out InputEventPtr eventPtr, Allocator.Temp);
        try
        {
            // The interop's Single wraps one float in a read-only field: the same bits, read as that struct.
            Il2CppSystem.Object boxed = Unsafe.As<float, Il2CppSystem.Single>(ref value).BoxIl2CppObject();
            InputControlExtensions.WriteValueFromObjectIntoEvent(control, eventPtr, boxed);
            InputSystem.QueueEvent(eventPtr);
        }
        finally
        {
            buffer.Dispose();
        }
    }
}
