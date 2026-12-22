using System;
using System.Collections.Generic;
using System.Linq;
using OTH.ModSettings.Core;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OTH.ModSettings.Game;

/// <summary>The keys and pad buttons the game's own actions use, as the player bound them, to name them in a conflict.</summary>
internal static class GameKeys
{
    public static List<KeyUse> Read(Texts texts, WarnOnce warnings)
    {
        var uses = new List<KeyUse>();
        try
        {
            var maps = GameInput.PlayerInputActions.asset.actionMaps;
            for (int mapIndex = 0; mapIndex < maps.Count; mapIndex++)
            {
                InputActionMap map = maps[mapIndex];
                var actions = map.actions;
                for (int index = 0; index < actions.Count; index++)
                {
                    Add(uses, texts.Game, map.name, actions[index]);
                }
            }
        }
        catch (Exception exception)
        {
            // The panel works without them.
            warnings.Warn($"The game's own keys could not be read, a conflict with them is not shown: {exception}");
        }

        return [.. uses.Distinct()];
    }

    private static void Add(List<KeyUse> uses, string owner, string map, InputAction action)
    {
        bool ctrl = false, shift = false, alt = false;
        var names = new List<string>();
        var bindings = action.bindings;
        for (int index = 0; index < bindings.Count; index++)
        {
            InputBinding binding = bindings[index];
            string path = binding.effectivePath ?? "";
            if (binding.isPartOfComposite && binding.name.StartsWith("modifier", StringComparison.OrdinalIgnoreCase))
            {
                ctrl |= path.Contains("ctrl", StringComparison.OrdinalIgnoreCase);
                shift |= path.Contains("shift", StringComparison.OrdinalIgnoreCase);
                alt |= path.Contains("alt", StringComparison.OrdinalIgnoreCase);
            }

            // By the path: the buttons are known without a pad connected.
            names.AddRange(ControlLabels.ButtonsOfPath(path));
        }

        // By the controls: a path can name a key by what the player's layout prints on it.
        var controls = action.controls;
        for (int index = 0; index < controls.Count; index++)
        {
            if (controls[index].TryCast<KeyControl>() is { } key && InputTap.NameOf(key.keyCode) is { } name)
            {
                names.Add(name);
            }
        }

        KeyPlaces places = KeyPlaceNames.OfGame(map, action.name);
        uses.AddRange(names.Select(name => new KeyUse(
            owner, $"{map}/{action.name}", new KeyCombination(ctrl, shift, alt, name), !(ctrl || shift || alt), places)));
    }
}
