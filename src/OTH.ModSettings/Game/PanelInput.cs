using System.Collections.Generic;
using OTH.ModSettings.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OTH.ModSettings.Game;

/// <summary>
/// What the player asks of the open panel: the game's own menu actions, so its keys and pad buttons, and LB, RB, Page Up
/// and Page Down to change mod, X and Delete to reset, Y and Backspace to go back to the value from before.
/// </summary>
internal sealed class PanelInput
{
    private readonly HeldMove held = new();
    private bool armed;

    /// <summary>The panel opened: the press that opened it does nothing in it until released.</summary>
    public void Begin() => armed = false;

    public List<PanelAction> Poll(double nowSeconds)
    {
        var actions = new List<PanelAction>();
        PlayerInputActions game = GameInput.PlayerInputActions;
        if (!armed)
        {
            armed = !game.m_UI_Submit.IsPressed() && !game.m_UI_Cancel.IsPressed()
                && game.m_UI_Navigate.ReadValue<Vector2>() == Vector2.zero;
            return actions;
        }

        Vector2 direction = game.m_UI_Navigate.ReadValue<Vector2>();
        if (held.Update(direction.x, direction.y, nowSeconds) is { } move)
        {
            actions.Add(move);
        }

        if (game.m_UI_Submit.WasPressedThisFrame())
        {
            actions.Add(PanelAction.Accept);
        }

        if (game.m_UI_Cancel.WasPressedThisFrame())
        {
            actions.Add(PanelAction.Back);
        }

        Gamepad? pad = Gamepad.current;
        Keyboard? keyboard = Keyboard.current;
        if (pad?.leftShoulder.wasPressedThisFrame == true || keyboard?[Key.PageUp].wasPressedThisFrame == true)
        {
            actions.Add(PanelAction.PreviousMod);
        }

        if (pad?.rightShoulder.wasPressedThisFrame == true || keyboard?[Key.PageDown].wasPressedThisFrame == true)
        {
            actions.Add(PanelAction.NextMod);
        }

        if (pad?.buttonWest.wasPressedThisFrame == true || keyboard?[Key.Delete].wasPressedThisFrame == true)
        {
            actions.Add(PanelAction.Reset);
        }

        if (pad?.buttonNorth.wasPressedThisFrame == true || keyboard?[Key.Backspace].wasPressedThisFrame == true)
        {
            actions.Add(PanelAction.Restore);
        }

        return actions;
    }

    /// <summary>Whether the combination is pressed this frame, with those modifiers and no other.</summary>
    public static bool Pressed(KeyCombination keys)
    {
        Keyboard? keyboard = Keyboard.current;
        return keyboard is not null
            && System.Enum.TryParse(keys.Key, out Key key)
            && keyboard[key].wasPressedThisFrame
            && keyboard.ctrlKey.isPressed == keys.Ctrl
            && keyboard.shiftKey.isPressed == keys.Shift
            && keyboard.altKey.isPressed == keys.Alt;
    }

    /// <summary>Whether the hints are the pad's: the game's word on the device used last.</summary>
    public static bool PadUsed => GameInput.LastInputSource == GameInput.InputSource.Gamepad;
}
