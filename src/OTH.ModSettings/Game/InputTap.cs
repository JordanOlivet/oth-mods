using System;
using System.Collections.Generic;
using System.Linq;
using OTH.ModSettings.Core;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace OTH.ModSettings.Game;

/// <summary>
/// Keeps the keyboard and the pads for the panel while a value is typed or a key waited for: their events are read here
/// and marked handled, so neither the game nor a mod that reads the keyboard directly sees the press. Unity's own
/// rebinding does the same. The keyboard's text goes on: it is another kind of event.
/// </summary>
internal sealed class InputTap
{
    private const float PressedAt = 0.5f;

    // By Unity's value, whose names hold synonyms: the right Alt key is "AltGr" as well.
    private static readonly Dictionary<Key, string> KeyNames = KeyCombination.KeyNames
        .Where(name => Enum.TryParse(name, out Key _))
        .ToDictionary(Enum.Parse<Key>);

    private readonly Dictionary<int, HeldControls> held = [];
    private readonly List<string> pressed = [];
    private readonly Il2CppSystem.Action<InputEventPtr, InputDevice> onEvent;
    private readonly WarnOnce warnings;
    private bool wanted;
    private bool listening;

    public InputTap(WarnOnce warnings)
    {
        this.warnings = warnings;
        onEvent = (Il2CppSystem.Action<InputEventPtr, InputDevice>)(Action<InputEventPtr, InputDevice>)OnEvent;
    }

    /// <summary>The last try to keep the input failed: what waits for it must end.</summary>
    public bool Failed { get; private set; }

    /// <summary>The name a setting gives a key; null for a key no setting can name.</summary>
    public static string? NameOf(Key key) => KeyNames.GetValueOrDefault(key);

    /// <summary>Keeps the input, or gives it back once everything held is up.</summary>
    public void Keep(bool keep)
    {
        if (keep && !wanted)
        {
            pressed.Clear();
            held.Clear();
            Failed = false;
            Hold(Keyboard.current);
            Hold(Gamepad.current);
            if (!listening)
            {
                InputSystem.onEvent += onEvent;
                listening = true;
            }
        }

        wanted = keep;
        if (listening && !wanted)
        {
            // A pad unplugged with a button down never says it is up.
            foreach (int gone in held.Keys.Where(id => InputSystem.GetDeviceById(id) is null).ToList())
            {
                held.Remove(gone);
            }
        }

        if (listening && !wanted && held.Values.All(device => device.Released))
        {
            Stop();
        }
    }

    /// <summary>The keys and pad buttons pressed since the last call, in order, by the names settings give them.</summary>
    public List<string> TakePressed()
    {
        List<string> taken = [.. pressed];
        pressed.Clear();
        return taken;
    }

    public bool IsHeld(params string[] controls) => held.Values.Any(device => controls.Any(device.IsHeld));

    private void Hold(InputDevice? device)
    {
        if (device is not null)
        {
            held[device.deviceId] = new HeldControls(Down(device, control => control.isPressed));
        }
    }

    private void Stop()
    {
        InputSystem.onEvent -= onEvent;
        listening = false;
    }

    private void OnEvent(InputEventPtr report, InputDevice device)
    {
        try
        {
            if (report.type != StateEvent.Type && report.type != DeltaStateEvent.Type)
            {
                return;
            }

            if (device.TryCast<Keyboard>() is null && device.TryCast<Gamepad>() is null)
            {
                return;
            }

            if (!held.TryGetValue(device.deviceId, out HeldControls? controls))
            {
                // A second pad, or one plugged in since.
                held[device.deviceId] = controls = new HeldControls([]);
            }

            // A control the report leaves out keeps its state.
            (IReadOnlyList<string> newly, bool keep) = controls.Report(Down(device, control =>
                InputControlExtensions.ReadValueFromEvent(control, report, out float value) ? value >= PressedAt : control.isPressed));
            if (wanted)
            {
                pressed.AddRange(newly);
            }

            report.handled = keep;
        }
        catch (Exception exception)
        {
            // Left to throw it would go through the game's input update; the input goes back to the game.
            warnings.Warn($"The keyboard could not be kept for the panel, the other mods hear it: {exception}");
            wanted = false;
            Failed = true;
            Stop();
        }
    }

    private static List<string> Down(InputDevice device, Func<ButtonControl, bool> isDown)
    {
        if (device.TryCast<Keyboard>() is { } keyboard)
        {
            return [.. KeyNames.Where(pair => isDown(keyboard[pair.Key])).Select(pair => pair.Value)];
        }

        return device.TryCast<Gamepad>() is { } pad ? [.. ControlLabels.PadButtons.Where(name => isDown(PadButton(pad, name)))] : [];
    }

    private static ButtonControl PadButton(Gamepad pad, string name) => name switch
    {
        "buttonSouth" => pad.buttonSouth,
        "buttonEast" => pad.buttonEast,
        "buttonWest" => pad.buttonWest,
        "buttonNorth" => pad.buttonNorth,
        "leftShoulder" => pad.leftShoulder,
        "rightShoulder" => pad.rightShoulder,
        "leftTrigger" => pad.leftTrigger,
        "rightTrigger" => pad.rightTrigger,
        "leftStickButton" => pad.leftStickButton,
        "rightStickButton" => pad.rightStickButton,
        "startButton" => pad.startButton,
        "selectButton" => pad.selectButton,
        "dpadUp" => pad.dpad.up,
        "dpadDown" => pad.dpad.down,
        "dpadLeft" => pad.dpad.left,
        "dpadRight" => pad.dpad.right,
        _ => throw new ArgumentException($"no pad button named {name}", nameof(name)),
    };
}
