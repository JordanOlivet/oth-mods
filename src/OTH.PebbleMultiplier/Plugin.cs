using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace OTH.PebbleMultiplier;

[BepInPlugin(Id, Name, Version)]
[BepInDependency(OthCoreMenu.CoreId, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "oth.pebblemultiplier";
    public const string Name = "OTH.PebbleMultiplier";
    public const string Version = "0.1.0";

    private ConfigEntry<int>? multiplierEntry;

    public override void Load()
    {
        multiplierEntry = Config.Bind(
            "General",
            "Multiplier",
            2,
            "Every pebble gain, refunds included, is multiplied by this whole number. 1 leaves the gains unchanged. Applied as soon as the file is saved, even while the game runs.");
        if (SwitchedOffInMenu(multiplierEntry))
        {
            Log.LogInfo($"{Name} {Version} switched off on OTH Mod Manager's MODS page: pebble gains stay unchanged");
            return;
        }
        MoneyPatch.Multiplier = Effective(multiplierEntry.Value);
        MoneyPatch.Apply(new Harmony(Id), Log);
        // An in-game configuration menu raises SettingChanged. A reload raises it too, but only after
        // BepInEx saved the file: a failed save swallows the event while the entry holds the new
        // value, so every reload is followed as well (ADR-004).
        multiplierEntry.SettingChanged += (_, _) => OnMultiplierChanged();
        Config.ConfigReloaded += (_, _) => OnMultiplierChanged();
        ConfigWatcher.Start(Config, Log);
        Log.LogInfo($"{Name} {Version} loaded: pebble gains x{MoneyPatch.Multiplier}");
    }

    /// <summary>
    /// Offers the multiplier in OTH Mod Manager's menu when it is installed (ADR-005), and says whether the
    /// user switched the mod off there. Without the menu the configuration file still sets the multiplier.
    /// </summary>
    private bool SwitchedOffInMenu(ConfigEntry<int> multiplier)
    {
        if (!IL2CPPChainloader.Instance.Plugins.ContainsKey(OthCoreMenu.CoreId))
        {
            return false;
        }
        try
        {
            if (!OthCoreMenu.Register(multiplier, Log))
            {
                Log.LogWarning($"OTH Mod Manager refused the registration (its warning above says why): the multiplier is set in {Config.ConfigFilePath} only");
                return false;
            }
        }
        catch (Exception exception)
        {
            Log.LogWarning($"OTH Mod Manager's menu is unavailable, the multiplier is set in {Config.ConfigFilePath} only: {exception}");
            return false;
        }
        Log.LogInfo("Multiplier offered on OTH Mod Manager's MODS page");
        try
        {
            return !OthCoreMenu.IsEnabled();
        }
        catch (Exception exception)
        {
            Log.LogWarning($"Cannot read the mod's switch on OTH Mod Manager's MODS page, so the mod runs: {exception}");
            return false;
        }
    }

    private void OnMultiplierChanged()
    {
        int previous = MoneyPatch.Multiplier;
        int current = Effective(multiplierEntry!.Value);
        if (current != previous)
        {
            MoneyPatch.Multiplier = current;
            Log.LogInfo($"Multiplier changed: x{previous} -> x{current}");
        }
    }

    private int Effective(int configured)
    {
        int effective = PebbleMath.EffectiveMultiplier(configured);
        if (effective != configured)
        {
            Log.LogWarning($"Multiplier {configured} in {Config.ConfigFilePath} is below 1: using {effective}, gains stay unchanged");
        }
        return effective;
    }
}
