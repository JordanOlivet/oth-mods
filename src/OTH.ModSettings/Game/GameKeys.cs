using System;
using System.Collections.Generic;
using System.Linq;
using OTH.ModSettings.Core;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace OTH.ModSettings.Game;

/// <summary>The keyboard keys the game's own actions use, as the player bound them, to name them in a conflict.</summary>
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
                    InputAction action = actions[index];
                    var controls = action.controls;
                    for (int control = 0; control < controls.Count; control++)
                    {
                        if (controls[control].TryCast<KeyControl>() is { } key && ControlCapture.NameOf(key.keyCode) is { } name)
                        {
                            uses.Add(new KeyUse(texts.Game, $"{map.name}/{action.name}", new KeyCombination(false, false, false, name), true));
                        }
                    }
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
}
