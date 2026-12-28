using System;
using BepInEx.Logging;
using HarmonyLib;
using TND.Upscaling.Framework.URP;
using UnityEngine;

namespace OTH.PerformanceTuning.Game;

/// <summary>Follows the upscaling framework as it prepares a camera: it has just written the mode's size, at every frame.</summary>
internal static class UpscalerHook
{
    // Static: Harmony calls a static method.
    private static ResolutionTuning? tuning;

    public static void Install(Harmony harmony, ResolutionTuning resolution, ManualLogSource log)
    {
        tuning = resolution;
        try
        {
            harmony.Patch(
                AccessTools.Method(typeof(UpscalingRendererFeature), nameof(UpscalingRendererFeature.BeginCameraRendering)),
                postfix: new HarmonyMethod(typeof(UpscalerHook), nameof(AfterBeginCamera)));
        }
        catch (Exception exception)
        {
            tuning = null;
            log.LogWarning($"Internal resolution: not installed, the game keeps its own: {exception}");
        }
    }

    private static void AfterBeginCamera(Camera __1) => tuning?.Apply(__1);
}
