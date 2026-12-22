using System;
using System.Collections.Generic;
using OTH.ModSettings.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OTH.ModSettings.Game;

/// <summary>
/// The keyboard while a value is typed: the characters as the player's layout gives them, and the keys that edit. The
/// game's menu actions are not read then, since Space or a letter may be one of them.
/// </summary>
internal sealed class TextKeys
{
    private const float FirstRepeatSeconds = 0.4f;
    private const float RepeatSeconds = 0.04f;

    private readonly List<char> typed = [];
    private readonly Il2CppSystem.Action<char> onText;
    private Keyboard? heard;
    private float nextErase;

    public TextKeys()
    {
        onText = (Il2CppSystem.Action<char>)(Action<char>)typed.Add;
    }

    /// <summary>Listens to the keyboard's text, or stops.</summary>
    public void Listen(bool wanted)
    {
        if (wanted == heard is not null)
        {
            return;
        }

        typed.Clear();
        if (heard is not null)
        {
            heard.remove_onTextInput(onText);
            heard = null;
        }
        else if (Keyboard.current is { } keyboard)
        {
            keyboard.add_onTextInput(onText);
            heard = keyboard;
        }
    }

    /// <summary>Gives this frame's characters to the text; true when it changed.</summary>
    public bool Edit(TypedText text)
    {
        bool changed = false;
        foreach (char character in typed)
        {
            changed |= text.Add(character);
        }

        typed.Clear();
        if (heard is null)
        {
            return changed;
        }

        var backspace = heard[Key.Backspace];
        if (backspace.wasPressedThisFrame || (backspace.isPressed && Time.unscaledTime >= nextErase))
        {
            nextErase = Time.unscaledTime + (backspace.wasPressedThisFrame ? FirstRepeatSeconds : RepeatSeconds);
            changed |= text.Erase();
        }

        return changed;
    }

    /// <summary>Enter or the pad's A keeps the value, Escape or B drops it.</summary>
    public static PanelAction? End()
    {
        Keyboard? keyboard = Keyboard.current;
        Gamepad? pad = Gamepad.current;
        if (keyboard?[Key.Enter].wasPressedThisFrame == true || keyboard?[Key.NumpadEnter].wasPressedThisFrame == true
            || pad?.buttonSouth.wasPressedThisFrame == true)
        {
            return PanelAction.Accept;
        }

        return keyboard?[Key.Escape].wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true ? PanelAction.Back : null;
    }
}
