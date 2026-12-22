using System;
using System.Collections.Generic;
using OTH.ModSettings.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OTH.ModSettings.Game;

/// <summary>
/// What is typed at the keyboard while a value is: the characters as the player's layout gives them.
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

    /// <summary>Gives this frame's characters to the text, and Backspace while it is held; true when it changed.</summary>
    public bool Edit(TypedText text, bool erasePressed, bool eraseHeld)
    {
        bool changed = false;
        foreach (char character in typed)
        {
            changed |= text.Add(character);
        }

        typed.Clear();
        if (erasePressed || (eraseHeld && Time.unscaledTime >= nextErase))
        {
            nextErase = Time.unscaledTime + (erasePressed ? FirstRepeatSeconds : RepeatSeconds);
            changed |= text.Erase();
        }

        return changed;
    }
}
