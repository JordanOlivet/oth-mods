using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using OTH.GarageStatistics.Core;
using UnityEngine;

namespace OTH.GarageStatistics.Game;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "oth.garagestatistics";
    public const string Name = "Garage Statistics";
    public const string Version = "0.3.0";

    public override void Load()
    {
        var settings = new GarageSettings(Config);
        var warnings = new WarnOnce(Log);
        var catalog = new Catalog(Log);
        var engines = new EngineModel(warnings);
        var scale = new ScaleBuilder(catalog, new StockCarReader(engines, warnings), Log, warnings);
        CardController? controller = null;
        var guard = new ModGuard(Name, Log.LogWarning, () => controller?.Close());
        var controls = new CardControls(settings, catalog, new CardInput(settings, warnings), new PadIcons(Log, warnings), Log);
        var icons = new CarIcons(Log, warnings);
        var source = new CardSource(catalog, scale, new LiveCarReader(engines, warnings), new PartsReader(Log, warnings), settings, icons, warnings);
        controller = new CardController(source, icons, settings, controls, new CogMarker(Log, warnings), Log, warnings);
        Config.SettingChanged += (_, _) => controller.SettingChanged();
        if (MerchantHooks.Install(new Harmony(Id), controller, scale, guard, Log))
        {
            AddComponent<GarageComponent>().Frame = new GarageFrame(controller, guard, Log);
        }

        Log.LogInfo($"{Name} {Version} loaded in game {Application.version}");
        Log.LogInfo(controls.Describe());
    }
}
