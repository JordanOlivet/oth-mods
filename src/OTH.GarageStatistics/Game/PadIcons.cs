using System;
using BepInEx.Logging;
using UnityEngine;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The game's pad button sprites (spec 4.10): its <c>InputIcons</c> asset, looked for on the menu's own input icons,
/// else among the loaded ones; up to five attempts two seconds apart per menu visit.
/// </summary>
internal sealed class PadIcons(ManualLogSource log, WarnOnce warnings)
{
    private const int MaxAttempts = 5;
    private const double AttemptEverySeconds = 2;

    private InputIcons? icons;
    private int attempts;
    private double nextAttempt;

    /// <summary>A new menu visit: the search starts again.</summary>
    public void Reset()
    {
        icons = null;
        attempts = 0;
        nextAttempt = 0;
    }

    /// <summary>Looks for the asset when an attempt is due; true when it was just found, so the hints change.</summary>
    public bool Search(ContextUIMerchantMenu context, double nowSeconds)
    {
        if (icons is not null || attempts >= MaxAttempts || nowSeconds < nextAttempt)
        {
            return false;
        }

        attempts++;
        nextAttempt = nowSeconds + AttemptEverySeconds;
        try
        {
            icons = FromMenu(context) ?? FromLoaded();
        }
        catch (Exception exception)
        {
            warnings.Warn($"Card hints: the game's button icons could not be read ({exception.GetType().Name}: {exception.Message}); the card's hints show the button names as text");
            attempts = MaxAttempts;
            return false;
        }

        if (icons is not null)
        {
            log.LogInfo($"Card hints: the game's button icons found ('{icons.name}') at attempt {attempts}");
            return true;
        }

        if (attempts == MaxAttempts)
        {
            warnings.Warn($"Card hints: the game's button icons were not found after {MaxAttempts} attempts; the card's hints show the button names as text");
        }

        return false;
    }

    /// <summary>The sprite of a pad control's icon name (<c>ControlNames.PadIcon</c>), null when it has none.</summary>
    public Sprite? Sprite(string iconName, bool playStation)
    {
        InputIcons.GamepadIcons? set = icons is null ? null : playStation ? icons.PS : icons.XBOX;
        if (set is null)
        {
            return null;
        }

        Sprite? sprite = iconName switch
        {
            "ButtonSouth" => set.ButtonSouth,
            "ButtonEast" => set.ButtonEast,
            "ButtonWest" => set.ButtonWest,
            "ButtonNorth" => set.ButtonNorth,
            "LeftShoulder" => set.LeftShoulder,
            "RightShoulder" => set.RightShoulder,
            "LeftTrigger" => set.LeftTrigger,
            "RightTrigger" => set.RightTrigger,
            "LeftStickPress" => set.LeftStickPress,
            "RightStickPress" => set.RightStickPress,
            "StartButton" => set.StartButton,
            "SelectButton" => set.SelectButton,
            "DpadUp" => set.DpadUp,
            "DpadDown" => set.DpadDown,
            "DpadLeft" => set.DpadLeft,
            "DpadRight" => set.DpadRight,
            _ => null,
        };
        return sprite == null ? null : sprite;
    }

    private static InputIcons? FromMenu(ContextUIMerchantMenu context)
    {
        foreach (UIInputActionIcon icon in context.GetComponentsInChildren<UIInputActionIcon>(true))
        {
            if (icon.inputIcons != null)
            {
                return icon.inputIcons;
            }
        }

        return null;
    }

    private static InputIcons? FromLoaded()
    {
        var loaded = Resources.FindObjectsOfTypeAll<InputIcons>();
        return loaded.Length > 0 ? loaded[0] : null;
    }
}
