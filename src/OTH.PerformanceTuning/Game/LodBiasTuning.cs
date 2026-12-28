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
    private (int Level, float Limit) unneeded;

    public void Check(bool afterFailure)
    {
        int level = QualitySettings.GetQualityLevel();
        if (!levels.TryGetValue(level, out LoweredValue? bias))
        {
            levels[level] = bias = new LoweredValue();
        }
        float current = QualitySettings.lodBias;
        if (bias.Next(current, settings.LodBias) is float wanted)
        {
            QualitySettings.lodBias = wanted;
        }
        else if (afterFailure)
        {
            wanted = current;
        }
        else
        {
            LogNoEffect(level, bias.Game);
            return;
        }
        // The plants are drawn by GPU Instancer, which has its own copy of the bias.
        GPUICoreAPI.UpdateParameterBufferData();
        log.LogInfo(FormattableString.Invariant($"LOD bias: {current} -> {wanted} at quality level {level}, the game's is {bias.Game}"));
    }

    private void LogNoEffect(int level, float game)
    {
        var now = (level, settings.LodBias);
        if (float.IsPositiveInfinity(now.LodBias) || game > now.LodBias || now == unneeded)
        {
            return;
        }
        unneeded = now;
        log.LogInfo(FormattableString.Invariant($"LOD bias: {now.LodBias} has no effect at quality level {level}, the game's is {game} already"));
    }
}
