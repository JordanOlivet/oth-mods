using System;
using System.Collections.Generic;
using System.Linq;
using OTH.ModSettings.Core;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OTH.ModSettings.Game;

/// <summary>Waits for the key or the pad button a setting takes, and names keys as the player's keyboard prints them.</summary>
internal static class ControlCapture
{
    // By Unity's value, whose names hold synonyms: the right Alt key is "AltGr" as well.
    private static readonly Dictionary<Key, string> KeyNames = KeyCombination.KeyNames
        .Where(name => Enum.TryParse(name, out Key _))
        .ToDictionary(Enum.Parse<Key>);

    private static readonly HashSet<Key> Modifiers =
        [Key.LeftShift, Key.RightShift, Key.LeftCtrl, Key.RightCtrl, Key.LeftAlt, Key.RightAlt];

    /// <summary>What this frame's press does to the setting that waits. Escape cancels; Delete clears where a mod takes no key.</summary>
    public static PanelEffect Poll(PanelState state)
    {
        Setting setting = state.Capturing!;
        Keyboard? keyboard = Keyboard.current;
        Gamepad? pad = Gamepad.current;
        if (keyboard?[Key.Escape].wasPressedThisFrame == true)
        {
            return state.Apply(PanelAction.Back);
        }

        if (setting.CanBeEmpty && keyboard?[Key.Delete].wasPressedThisFrame == true)
        {
            return state.Apply(PanelAction.Reset);
        }

        if (setting.Kind == SettingKind.PadButton)
        {
            string? pressed = pad is null ? null : ControlLabels.PadButtons.FirstOrDefault(name => Button(pad, name).wasPressedThisFrame);
            return pressed is null ? default : state.CaptureButton(pressed);
        }

        if (pad?.buttonEast.wasPressedThisFrame == true)
        {
            return state.Apply(PanelAction.Back);
        }

        if (pad?.buttonWest.wasPressedThisFrame == true)
        {
            return state.Apply(PanelAction.Reset);
        }

        return keyboard is not null && Pressed(keyboard, setting.TakesModifiers) is { } keys ? state.Capture(keys) : default;
    }

    /// <summary>The character the player's layout gives a key; null when there is no keyboard.</summary>
    public static string? LayoutName(string key) =>
        Keyboard.current is { } keyboard && Enum.TryParse(key, out Key code) ? keyboard[code].displayName : null;

    /// <summary>The name a setting gives a key; null for a key no setting can name.</summary>
    public static string? NameOf(Key key) => KeyNames.GetValueOrDefault(key);

    private static KeyCombination? Pressed(Keyboard keyboard, bool withModifiers)
    {
        foreach ((Key key, string name) in KeyNames)
        {
            // With modifiers, Shift alone is the start of a combination.
            if (keyboard[key].wasPressedThisFrame && !(withModifiers && Modifiers.Contains(key)))
            {
                return withModifiers
                    ? new KeyCombination(keyboard.ctrlKey.isPressed, keyboard.shiftKey.isPressed, keyboard.altKey.isPressed, name)
                    : new KeyCombination(false, false, false, name);
            }
        }

        return null;
    }

    private static ButtonControl Button(Gamepad pad, string name) => name switch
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
