using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace OTH.PebbleMultiplier;

[BepInPlugin(Id, Name, Version)]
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
        MoneyPatch.Multiplier = Effective(multiplierEntry.Value);
        MoneyPatch.Apply(new Harmony(Id), Log);
        // A reload from the watcher, or an in-game configuration menu, raises this event.
        multiplierEntry.SettingChanged += (_, _) => OnMultiplierChanged();
        ConfigWatcher.Start(Config, Log);
        Log.LogInfo($"{Name} {Version} loaded: pebble gains x{MoneyPatch.Multiplier}");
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
