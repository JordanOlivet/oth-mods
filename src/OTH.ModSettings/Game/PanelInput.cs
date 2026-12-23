using System.Collections.Generic;
using OTH.ModSettings.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OTH.ModSettings.Game;

/// <summary>
/// What the player asks of the open panel: copies of the game's own menu actions, so its keys and pad buttons as the player
/// bound them, while the game's are off (<see cref="GameHold.Silence"/>); and LB, RB, Page Up and Page Down to change mod, X and Delete to reset, Y and Backspace to go back to the value from before, the left stick's press and Insert to mark a favorite; F3 to search, since Ctrl+F opens the game's feedback page.
/// </summary>
internal sealed class PanelInput
{
    private readonly HeldMove held = new();
    private InputAction? navigate;
    private InputAction? submit;
    private InputAction? cancel;
    private bool armed;

    /// <summary>The panel opened.</summary>
    public void Listen()
    {
        PlayerInputActions game = GameInput.PlayerInputActions;
        navigate = Copy(game.m_UI_Navigate);
        submit = Copy(game.m_UI_Submit);
        cancel = Copy(game.m_UI_Cancel);
        Begin();
    }

    /// <summary>The panel closed.</summary>
    public void Stop()
    {
        navigate?.Dispose();
        submit?.Dispose();
        cancel?.Dispose();
        navigate = submit = cancel = null;
    }

    /// <summary>What is held now does nothing in the panel until released.</summary>
    public void Begin() => armed = false;

    public List<PanelAction> Poll(double nowSeconds)
    {
        var actions = new List<PanelAction>();
        if (navigate is null || submit is null || cancel is null)
        {
            return actions;
        }

        if (!armed)
        {
            armed = !submit.IsPressed() && !cancel.IsPressed()
                && navigate.ReadValue<Vector2>() == Vector2.zero;
            return actions;
        }

        Vector2 direction = navigate.ReadValue<Vector2>();
        if (held.Update(direction.x, direction.y, nowSeconds) is { } move)
        {
            actions.Add(move);
        }

        if (submit.WasPressedThisFrame())
        {
            actions.Add(PanelAction.Accept);
        }

        if (cancel.WasPressedThisFrame())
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

        if (pad?.leftStickButton.wasPressedThisFrame == true || keyboard?[Key.Insert].wasPressedThisFrame == true)
        {
            actions.Add(PanelAction.Favorite);
        }

        if (keyboard?[Key.F3].wasPressedThisFrame == true)
        {
            actions.Add(PanelAction.Search);
        }

        return actions;
    }

    private static InputAction Copy(InputAction action)
    {
        InputAction copy = action.Clone();
        copy.Enable();
        return copy;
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
