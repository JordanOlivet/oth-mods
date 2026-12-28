using BepInEx;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using UnityEngine;

namespace OTH.PerformanceTuning.Game;

[BepInPlugin(Id, Name, Version)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "oth.performancetuning";
    public const string Name = "Performance Tuning";
    public const string Version = "0.1.0";

    public override void Load()
    {
        var settings = new TuningSettings(Config);
        var resolution = new ResolutionTuning(settings, Log);
        var frame = new TuningFrame(resolution, new LodBiasTuning(settings, Log), new GrassTuning(settings, Log), Log);
        AddComponent<TuningComponent>().Frame = frame;
        UpscalerHook.Install(new Harmony(Id), resolution, Log);
        Log.LogInfo($"{Name} {Version} loaded in game {Application.version}: {settings.Describe()}");
    }
}
