using System;
using System.Collections.Generic;

namespace OTH.ModSettings.Core;

/// <summary>What the controls pressed mean for a panel that waits for a key or a button, or for a typed value.</summary>
internal static class ControlCapture
{
    private static readonly HashSet<string> Modifiers = ["LeftShift", "RightShift", "LeftCtrl", "RightCtrl", "LeftAlt", "RightAlt"];

    /// <summary>
    /// Gives a pressed control to the setting that waits. Escape cancels, Delete clears where the mod takes no key;
    /// for a key, so do the pad's B and X. <paramref name="isHeld"/> says whether one of those keys is down.
    /// </summary>
    public static PanelEffect Capture(PanelState state, string control, Func<string[], bool> isHeld)
    {
        Setting setting = state.Capturing!;
        bool button = ControlLabels.ButtonNamed(control) == control;
        if (control == "Escape")
        {
            return state.Apply(PanelAction.Back);
        }

        if (control == "Delete" && setting.CanBeEmpty)
        {
            return state.Apply(PanelAction.Reset);
        }

        if (setting.Kind == SettingKind.PadButton)
        {
            return button ? state.CaptureButton(control) : default;
        }

        if (button)
        {
            return control switch
            {
                "buttonEast" => state.Apply(PanelAction.Back),
                "buttonWest" => state.Apply(PanelAction.Reset),
                _ => default,
            };
        }

        // Where the mod knows modifiers, Shift alone is the start of a combination.
        return setting.TakesModifiers && Modifiers.Contains(control)
            ? default
            : state.Capture(new KeyCombination(
                setting.TakesModifiers && isHeld(["LeftCtrl", "RightCtrl"]),
                setting.TakesModifiers && isHeld(["LeftShift", "RightShift"]),
                setting.TakesModifiers && isHeld(["LeftAlt", "RightAlt"]),
                control));
    }

    /// <summary>Whether a pressed control ends the typing: Enter or the pad's A keeps the value, Escape or B drops it.</summary>
    public static PanelAction? EndOfTyping(string control) => control switch
    {
        "Enter" or "NumpadEnter" or "buttonSouth" => PanelAction.Accept,
        "Escape" or "buttonEast" => PanelAction.Back,
        _ => null,
    };
}
