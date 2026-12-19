using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace OTH.GarageStatistics.Game;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "oth.garagestatistics";
    public const string Name = "OTH.GarageStatistics";
    public const string Version = "0.1.0";

    private static ScaleBuilder? scale;

    public override void Load()
    {
        var warnings = new WarnOnce(Log);
        scale = new ScaleBuilder(new Catalog(Log), new StockCarReader(new EngineModel(warnings), warnings), Log, warnings);
        var harmony = new Harmony(Id);
        harmony.Patch(
            AccessTools.Method(typeof(StateMerchantMenu), nameof(StateMerchantMenu.Open)),
            postfix: new HarmonyMethod(typeof(Plugin), nameof(OpenPostfix)));
        Log.LogInfo($"{Name} {Version} loaded in game {Application.version}");
    }

    // The scale needs the game's inventory, ready once a menu can open: the first opening builds it.
    private static void OpenPostfix() => scale?.EnsureBuilt();
}
