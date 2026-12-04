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

    public override void Load()
    {
        ConfigEntry<int> entry = Config.Bind(
            "General",
            "Multiplier",
            2,
            "Every pebble gain, refunds included, is multiplied by this whole number. 1 leaves the gains unchanged. Read at game start.");
        int multiplier = entry.Value;
        if (multiplier < 1)
        {
            Log.LogWarning($"Multiplier {multiplier} in {Config.ConfigFilePath} is below 1: using 1, gains stay unchanged");
            multiplier = 1;
        }
        MoneyPatch.Apply(new Harmony(Id), multiplier, Log);
        Log.LogInfo($"{Name} {Version} loaded: pebble gains x{multiplier}");
    }
}
