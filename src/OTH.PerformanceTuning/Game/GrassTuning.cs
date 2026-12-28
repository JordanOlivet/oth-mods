using System;
using System.Collections.Generic;
using BepInEx.Logging;
using GPUInstancerPro;
using GPUInstancerPro.TerrainModule;
using OTH.PerformanceTuning.Core;

namespace OTH.PerformanceTuning.Game;

/// <summary>Holds the distance where each kind of grass starts to thin out under the player's limit.</summary>
internal sealed class GrassTuning(TuningSettings settings, ManualLogSource log)
{
    // Kept from one map to the next: should the game keep a plant, its own value is not lost; a new plant at the same
    // address comes with a value that was not written here, and starts afresh.
    private readonly Dictionary<IntPtr, LoweredValue> plants = new();

    public void Check(bool afterFailure)
    {
        GPUIDetailManager? manager = SceneReferences.Instance?.gpuiDetailManager;
        if (manager == null || manager._prototypeDataArray == null)
        {
            return;
        }
        int changed = 0;
        string change = "";
        foreach (GPUIDetailPrototypeData? plant in manager._prototypeDataArray)
        {
            if (plant == null)
            {
                continue;
            }
            if (!plants.TryGetValue(plant.Pointer, out LoweredValue? distance))
            {
                plants[plant.Pointer] = distance = new LoweredValue();
            }
            float current = plant.densityReduceDistance;
            if (distance.Next(current, settings.GrassDistance) is not float wanted)
            {
                continue;
            }
            plant.densityReduceDistance = wanted;
            changed++;
            change = FormattableString.Invariant($"{current} -> {wanted} m, the game's is {distance.Game}");
        }
        if (changed == 0 && !afterFailure)
        {
            return;
        }
        foreach (GPUIDetailPrototypeData? plant in manager._prototypeDataArray)
        {
            plant?.SetParameterBufferData();
        }
        // At once, and without reading the terrains' grass again, which did not change.
        manager.RequireUpdate(true, false);
        GPUICoreAPI.UpdateParameterBufferData();
        log.LogInfo(changed == 0 ? "Full grass distance: sent again after the failure" : $"Full grass distance: {change} ({changed} kinds of plants)");
    }
}
