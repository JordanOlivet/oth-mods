using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OTH.CoDriver.Game;

/// <summary>
/// What the <c>pad</c> command plays: a virtual pad added to Unity's Input System, whose buttons are pressed and
/// released as state events, so the game reads them as a player's pad (ADR-017).
/// </summary>
internal static class PadPress
{
    private const string DeviceName = "CoDriverPad";

    private static Gamepad? pad;

    public static IReadOnlyDictionary<string, object?> Add(string layout)
    {
        if (pad != null)
        {
            InputSystem.RemoveDevice(pad);
            pad = null;
        }
        // The non-generic call: a generic one needs its instantiation compiled into the game (ADR-014).
        InputDevice device = InputSystem.AddDevice(layout, DeviceName, null);
        Gamepad? added = device.TryCast<Gamepad>();
        if (added == null)
        {
            InputSystem.RemoveDevice(device);
            throw new InvalidOperationException($"the layout {layout} makes a {device.GetIl2CppType().Name}, not a pad");
        }
        pad = added;
        added.MakeCurrent();
        return new Dictionary<string, object?>
        {
            ["device"] = added.path,
            ["layout"] = added.layout,
            ["type"] = added.GetIl2CppType().Name,
        };
    }

    public static IReadOnlyDictionary<string, object?> Press(string button)
    {
        Gamepad current = Current();
        ButtonControl control = Button(current, button);
        if (!current.enabled)
        {
            // The Input System drops a disabled device's events: the button would do nothing, silently.
            throw new InvalidOperationException("the virtual pad is disabled in the game's input");
        }
        current.MakeCurrent();
        InputStateWriter.Queue(current, (control, 1f));
        return new Dictionary<string, object?> { ["control"] = control.path };
    }

    public static void Release(string button)
    {
        Gamepad current = Current();
        InputStateWriter.Queue(current, (Button(current, button), 0f));
    }

    private static Gamepad Current()
    {
        if (pad == null || !pad.added)
        {
            throw new InvalidOperationException("the virtual pad is not in the game's input");
        }
        return pad;
    }

    // The names of Gamepad's properties, as OTH.GarageStatistics's settings name its buttons: the layout's own
    // control names differ for some (select, rightStickPress).
    private static ButtonControl Button(Gamepad gamepad, string button) => button switch
    {
        "buttonSouth" => gamepad.buttonSouth,
        "buttonEast" => gamepad.buttonEast,
        "buttonWest" => gamepad.buttonWest,
        "buttonNorth" => gamepad.buttonNorth,
        "leftShoulder" => gamepad.leftShoulder,
        "rightShoulder" => gamepad.rightShoulder,
        "leftTrigger" => gamepad.leftTrigger,
        "rightTrigger" => gamepad.rightTrigger,
        "leftStickButton" => gamepad.leftStickButton,
        "rightStickButton" => gamepad.rightStickButton,
        "startButton" => gamepad.startButton,
        "selectButton" => gamepad.selectButton,
        "dpadUp" => gamepad.dpad.up,
        "dpadDown" => gamepad.dpad.down,
        "dpadLeft" => gamepad.dpad.left,
        "dpadRight" => gamepad.dpad.right,
        _ => throw new InvalidOperationException($"no pad button named {button}"),
    };
}
