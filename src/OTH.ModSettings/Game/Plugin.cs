using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using OTH.ModSettings.Core;
using UnityEngine;

namespace OTH.ModSettings.Game;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Id = ModCatalog.OwnId;
    public const string Name = "Mod Settings";
    public const string Version = "0.3.0";

    public override void Load()
    {
        var warnings = new WarnOnce(Log);
        var settings = new MenuSettings(Config);
        var settingsButton = new SettingsMenuButton(Log, warnings);
        var pauseButton = new PauseMenuButton(Log, warnings);
        try
        {
            settingsButton.Install(new Harmony(Id));
        }
        catch (Exception exception)
        {
            // The key still opens the panel.
            Log.LogWarning($"No Mods button in the game's settings menu, its opening could not be hooked: {exception}");
        }

        try
        {
            pauseButton.Install(new Harmony(Id));
        }
        catch (Exception exception)
        {
            Log.LogWarning($"No Mods button in the game's pause menu, its opening could not be hooked: {exception}");
        }

        try
        {
            GameHold.Install(new Harmony(Id));
        }
        catch (Exception exception)
        {
            // The game's actions are still turned off at each frame: only a press that changes the device can act twice.
            Log.LogWarning($"A press that changes the input device may act on the game behind the panel, its input could not be hooked: {exception}");
        }

        var controller = new PanelController(new ModReader(CompletingFile.Embedded(), Log, warnings), settings, settingsButton, pauseButton, Log, warnings);
        AddComponent<PanelComponent>().Frame = new PanelFrame(controller, Log, warnings);
        Log.LogInfo($"{Name} {Version} loaded in game {Application.version}: opened with '{settings.OpenKey.Value}'");
    }
}
