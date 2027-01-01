using System;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace OTH.ModSettings.Game;

/// <summary>
/// The "Mods" button of the game's settings menu (ADR-019): a copy of the menu's last button, placed after it, so no
/// button is named and none the game adds or removes breaks it.
/// </summary>
internal sealed class SettingsMenuButton(ManualLogSource log, WarnOnce warnings)
{
    private const string ButtonName = "OTH.ModSettings.Button";
    private const double GiveUpSeconds = 8;

    // Harmony's postfix is static.
    private static StateSettingsMenu? opened;

    private StateSettingsMenu? pending;
    private double giveUpAt;

    public void Install(Harmony harmony)
    {
        MethodInfo open = AccessTools.Method(typeof(StateSettingsMenu), nameof(StateSettingsMenu.Open))
            ?? throw new MissingMethodException(nameof(StateSettingsMenu), nameof(StateSettingsMenu.Open));
        harmony.Patch(open, postfix: new HarmonyMethod(typeof(SettingsMenuButton), nameof(AfterOpen)));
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

        if (pending.settingsMenuUIContext != null && pending.settingsMenuButtons?.Count > 0)
        {
            StateSettingsMenu menu = pending;
            pending = null;
            Add(menu, text, onPressed);
        }
        else if (nowSeconds >= giveUpAt)
        {
            pending = null;
            warnings.Warn($"The settings menu showed no button after {GiveUpSeconds} s: no Mods button in it, the panel's key still opens the panel");
        }
    }

    private void Add(StateSettingsMenu menu, string text, Action onPressed)
    {
        UIButtonSelector model = Last(menu);
        if (model.gameObject.name == ButtonName)
        {
            return;
        }

        UIButtonSelector button = MenuButton.CopyAfter(model, ButtonName, text, onPressed);
        menu.settingsMenuButtons.Add(button);
        log.LogInfo($"Mods button added to the settings menu after '{model.name}'");
    }

    private static UIButtonSelector Last(StateSettingsMenu menu)
    {
        UIButtonSelector? last = null;
        foreach (UIButtonSelector button in menu.settingsMenuButtons)
        {
            if (button != null && button.gameObject.activeSelf && (last is null || button.transform.GetSiblingIndex() > last.transform.GetSiblingIndex()))
            {
                last = button;
            }
        }

        return last ?? throw new InvalidOperationException("the settings menu has no active button");
    }

    private static void AfterOpen(StateSettingsMenu __instance) => opened = __instance;
}
