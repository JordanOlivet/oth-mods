using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace OTH.ModSettings.Game;

/// <summary>The "Mods" button of the game's pause menu, for who forgot the panel's key: a copy of "Settings", placed right after it.</summary>
internal sealed class PauseMenuButton(ManualLogSource log, WarnOnce warnings)
{
    private const string ButtonName = "OTH.ModSettings.PauseButton";
    private const double GiveUpSeconds = 8;

    // Harmony's postfix is static.
    private static StatePauseMenu? opened;

    private StatePauseMenu? pending;
    private double giveUpAt;

    public void Install(Harmony harmony)
    {
        MethodInfo open = AccessTools.Method(typeof(StatePauseMenu), nameof(StatePauseMenu.Open))
            ?? throw new MissingMethodException(nameof(StatePauseMenu), nameof(StatePauseMenu.Open));
        harmony.Patch(open, postfix: new HarmonyMethod(typeof(PauseMenuButton), nameof(AfterOpen)));
    }

    /// <summary>Adds the button once the menu's objects exist, a few frames after the menu opened.</summary>
    public void Tick(double nowSeconds, string text, Action onPressed)
    {
        if (opened is not null)
        {
            pending = opened;
            opened = null;
            giveUpAt = nowSeconds + GiveUpSeconds;
        }

        if (pending is null)
        {
            return;
        }

        if (pending.contextUIPauseMenu != null && pending.selectables?.Count > 0)
        {
            StatePauseMenu menu = pending;
            pending = null;
            Add(menu, text, onPressed);
        }
        else if (nowSeconds >= giveUpAt)
        {
            pending = null;
            warnings.Warn($"The pause menu showed no button after {GiveUpSeconds} s: no Mods button in it, the panel's key still opens the panel");
        }
    }

    private void Add(StatePauseMenu menu, string text, Action onPressed)
    {
        UIButtonSelector model = menu.contextUIPauseMenu.SettingsMenuButton;
        if (model.transform.parent.Find(ButtonName) != null)
        {
            return;
        }

        UIButtonSelector button = MenuButton.CopyAfter(model, ButtonName, text, onPressed);
        menu.selectables.Insert(menu.selectables.IndexOf(model) + 1, button);
        log.LogInfo($"Mods button added to the pause menu after '{model.name}'");
    }

    private static void AfterOpen(StatePauseMenu __instance) => opened = __instance;
}
