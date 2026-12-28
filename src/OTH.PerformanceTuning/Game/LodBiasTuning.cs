using System;
using System.Collections.Generic;
using BepInEx.Logging;
using GPUInstancerPro;
using OTH.PerformanceTuning.Core;
using UnityEngine;

namespace OTH.PerformanceTuning.Game;

/// <summary>Holds the LOD bias under the player's limit. The engine keeps one per quality level, so each has its memory.</summary>
internal sealed class LodBiasTuning(TuningSettings settings, ManualLogSource log)
{
    private readonly Dictionary<int, LoweredValue> levels = new();

    public void Check()
    {
        int level = QualitySettings.GetQualityLevel();
        if (!levels.TryGetValue(level, out LoweredValue? bias))
        {
            levels[level] = bias = new LoweredValue();
        }
        float current = QualitySettings.lodBias;
        if (bias.Next(current, settings.LodBias) is not float wanted)
        {
            return;
        }
        QualitySettings.lodBias = wanted;
        // The plants are drawn by GPU Instancer, which has its own copy of the bias.
        GPUICoreAPI.UpdateParameterBufferData();
        log.LogInfo(FormattableString.Invariant($"LOD bias: {current} -> {wanted} at quality level {level}, the game's is {bias.Game}"));
    }
}
