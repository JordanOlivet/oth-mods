using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using OTH.GarageStatistics.Core;
using UnityEngine;

namespace OTH.GarageStatistics.Game;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "oth.garagestatistics";
    public const string Name = "OTH.GarageStatistics";
    public const string Version = "0.1.0";

    public override void Load()
    {
        ConfigEntry<bool> enabled = Config.Bind("Card", "Enabled", true, "Show the performance card in the mechanic menu.");
        var warnings = new WarnOnce(Log);
        var catalog = new Catalog(Log);
        var engines = new EngineModel(warnings);
        var scale = new ScaleBuilder(catalog, new StockCarReader(engines, warnings), Log, warnings);
        CardController? controller = null;
        var guard = new ModGuard(Name, Log.LogWarning, () => controller?.Close());
        controller = new CardController(new CardSource(catalog, scale, new LiveCarReader(engines, warnings), new PartsReader(Log, warnings), warnings), enabled, Log, warnings);
        if (MerchantHooks.Install(new Harmony(Id), controller, scale, guard, Log))
        {
            AddComponent<GarageComponent>().Frame = new GarageFrame(controller, guard, Log);
        }

        Log.LogInfo($"{Name} {Version} loaded in game {Application.version}");
    }
}
