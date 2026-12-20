using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using OTH.GarageStatistics.Core;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OTH.GarageStatistics.Game;

/// <summary>Which hints the footer shows: the keyboard's, or a pad's in its family's names.</summary>
internal enum HintDevice
{
    Keyboard,
    Xbox,
    PlayStation,
}

/// <summary>
/// Reads the card's keys and pad buttons while the card shows (spec 4.11), and which device the player used last
/// (4.10). Setting texts are parsed again only when they change; a text that names no key or button falls back on the
/// default with one warning.
/// </summary>
internal sealed class CardInput(GarageSettings settings, WarnOnce warnings)
{
    private const double DeviceCheckSeconds = 0.25;

    private readonly TapHold tabButton = new();
    private readonly TapHold compareButton = new();
    private readonly Dictionary<string, (string Text, Key Key)> keys = [];
    private readonly Dictionary<string, (string Text, string Control)> padControls = [];
    private double nextDeviceCheck;

    public HintDevice Device { get; private set; } = HintDevice.Keyboard;

    public Key TabPerformanceKey => KeyOf(settings.KeyTabPerformance, GarageSettings.DefaultKeyTabPerformance);

    public Key TabDrivingKey => KeyOf(settings.KeyTabDriving, GarageSettings.DefaultKeyTabDriving);

    public Key CompareKey => KeyOf(settings.KeyCompare, GarageSettings.DefaultKeyCompare);

    public Key ComparePreviousKey => KeyOf(settings.KeyComparePrevious, GarageSettings.DefaultKeyComparePrevious);

    public Key CompareNextKey => KeyOf(settings.KeyCompareNext, GarageSettings.DefaultKeyCompareNext);

    public Key CogMarkerKey => KeyOf(settings.KeyCogMarker, GarageSettings.DefaultKeyCogMarker);

    public string PadTabControl => PadOf(settings.PadTab, GarageSettings.DefaultPadTab);

    public string PadCompareControl => PadOf(settings.PadCompare, GarageSettings.DefaultPadCompare);

    public double HoldSeconds => ControlNames.HoldSeconds(settings.HoldSeconds.Value);

    /// <summary>The card appeared: a pad button held now does nothing until released, and the device is read at once.</summary>
    public void Begin()
    {
        tabButton.Block();
        compareButton.Block();
        nextDeviceCheck = 0;
    }

    /// <summary>The actions of this frame's keys and pad gestures; <paramref name="deviceChanged"/> when the hints must change.</summary>
    public List<CardAction> Poll(double nowSeconds, out bool deviceChanged)
    {
        var actions = new List<CardAction>();
        if (Keyboard.current is { } keyboard)
        {
            Pressed(keyboard, TabPerformanceKey, CardAction.ShowPerformance, actions);
            Pressed(keyboard, TabDrivingKey, CardAction.ShowDriving, actions);
            Pressed(keyboard, CompareKey, CardAction.ToggleCompare, actions);
            Pressed(keyboard, ComparePreviousKey, CardAction.PreviousCompareCar, actions);
            Pressed(keyboard, CompareNextKey, CardAction.NextCompareCar, actions);
            Pressed(keyboard, CogMarkerKey, CardAction.TogglePin, actions);
        }

        Gamepad? pad = Gamepad.current;
        double hold = HoldSeconds;
        switch (tabButton.Update(IsPressed(pad, PadTabControl), nowSeconds, hold))
        {
            case PadGesture.Tap:
                actions.Add(CardAction.SwitchTab);
                break;
            case PadGesture.Hold:
                actions.Add(CardAction.TogglePin);
                break;
        }

        switch (compareButton.Update(IsPressed(pad, PadCompareControl), nowSeconds, hold))
        {
            case PadGesture.Tap:
                actions.Add(CardAction.NextCompareCar);
                break;
            case PadGesture.Hold:
                actions.Add(CardAction.CompareOff);
                break;
        }

        deviceChanged = false;
        if (nowSeconds >= nextDeviceCheck)
        {
            nextDeviceCheck = nowSeconds + DeviceCheckSeconds;
            HintDevice device = DeviceOf(pad);
            deviceChanged = device != Device;
            Device = device;
        }

        return actions;
    }

    private static void Pressed(Keyboard keyboard, Key key, CardAction action, List<CardAction> actions)
    {
        if (keyboard[key].wasPressedThisFrame)
        {
            actions.Add(action);
        }
    }

    private static bool IsPressed(Gamepad? pad, string control) => pad is not null && Button(pad, control).isPressed;

    // The settings name the Gamepad's properties (selectButton, rightStickButton), not the layout's control names
    // (select, rightStickPress): a lookup by name finds nothing for those, so each one goes through its property.
    private static ButtonControl Button(Gamepad pad, string control) => control switch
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
        _ => throw new System.ArgumentException($"no pad button named {control}", nameof(control)),
    };

    // The pad's hints when a pad exists and the game says the player used it last (spec 4.10).
    private HintDevice DeviceOf(Gamepad? pad)
    {
        if (pad is null)
        {
            return HintDevice.Keyboard;
        }

        bool padUsed;
        try
        {
            GameInput.InputSource source = GameInput.LastInputSource;
            padUsed = source == GameInput.InputSource.Gamepad
                || (source is not GameInput.InputSource.Keyboard and not GameInput.InputSource.Mouse
                    && GameInput.ControlScheme == GameInput.ControlSchemeType.Gamepad);
        }
        catch (Exception exception)
        {
            warnings.Warn($"Card hints: the device used last could not be read ({exception.GetType().Name}: {exception.Message}); it shows the keyboard hints");
            return HintDevice.Keyboard;
        }

        if (!padUsed)
        {
            return HintDevice.Keyboard;
        }

        string type = pad.GetIl2CppType().Name;
        return type.Contains("DualShock", StringComparison.Ordinal) || type.Contains("DualSense", StringComparison.Ordinal)
            ? HintDevice.PlayStation
            : HintDevice.Xbox;
    }

    private Key KeyOf(ConfigEntry<string> entry, string fallback)
    {
        string text = entry.Value ?? "";
        if (keys.TryGetValue(entry.Definition.Key, out var cached) && cached.Text == text)
        {
            return cached.Key;
        }

        if (!TryKey(ControlNames.KeyCandidate(text), out Key key))
        {
            warnings.Warn($"Card keys: '{text}' in {entry.Definition.Key} is not a key name; the default {fallback} is used");
            TryKey(fallback, out key);
        }

        keys[entry.Definition.Key] = (text, key);
        return key;
    }

    private static bool TryKey(string? name, out Key key) =>
        Enum.TryParse(name, ignoreCase: true, out key) && key != Key.None && Enum.IsDefined(key);

    private string PadOf(ConfigEntry<string> entry, string fallback)
    {
        string text = entry.Value ?? "";
        if (padControls.TryGetValue(entry.Definition.Key, out var cached) && cached.Text == text)
        {
            return cached.Control;
        }

        string? control = ControlNames.PadControl(text);
        if (control is null)
        {
            warnings.Warn($"Card pad: '{text}' in {entry.Definition.Key} is not a pad button; the default {fallback} is used");
            control = fallback;
        }

        padControls[entry.Definition.Key] = (text, control);
        return control;
    }
}
