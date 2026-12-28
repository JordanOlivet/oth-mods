using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using GPUInstancerPro.TerrainModule;
using TND.Upscaling.Framework;
using TND.Upscaling.Framework.URP;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OTH.CoDriver.Game;

/// <summary>What the graphics settings are worth in the running game, and the game's own options applied for a run.</summary>
internal static class GraphicsProbe
{
    /// <summary>The values a graphics mod changes; an upscaler or a map that is not there is null.</summary>
    public static IReadOnlyDictionary<string, object?> Read()
    {
        return new Dictionary<string, object?>
        {
            ["qualityLevel"] = QualitySettings.GetQualityLevel(),
            ["lodBias"] = Math.Round(QualitySettings.lodBias, 4),
            // Read outside of the cameras' rendering, where the upscaler sets its own ratio for the time of a camera.
            ["renderScale"] = Rounded(UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.TryCast<UniversalRenderPipelineAsset>()?.renderScale),
            ["upscaler"] = Upscaler(),
            ["grass"] = Grass(),
        };
    }

    public static IReadOnlyDictionary<string, object?> Apply(string option, int level)
    {
        GraphicsSettingsState settings = UnityEngine.Object.FindObjectOfType<FPSBenchmarkTool>()?.graphicsSettingsState
            ?? throw new InvalidOperationException("the graphics options are reached through the game's benchmark, which does not run");
        // The preset is the one option whose method does not start with Apply.
        string method = option == "QualityPreset" ? "ActivateQualityPreset" : "Apply" + option;
        MethodInfo apply = typeof(GraphicsSettingsState).GetMethod(method, [typeof(int)])
            ?? throw new InvalidOperationException($"the game has no graphics option {option}");
        apply.Invoke(settings, BindingFlags.DoNotWrapExceptions, null, [level], null);
        return new Dictionary<string, object?> { ["option"] = option, ["level"] = level };
    }

    private static Dictionary<string, object?>? Upscaler()
    {
        UpscalerController_URP? controller = Camera.main?.GetComponent<UpscalerController_URP>();
        if (controller == null)
        {
            return null;
        }
        return new Dictionary<string, object?>
        {
            ["enabled"] = controller.enabled,
            ["quality"] = controller.qualityMode.ToString(),
            ["ratio"] = Rounded(UpscalerController.GetScaleFactor(controller.qualityMode)),
            ["display"] = Size(controller._displaySize),
            ["maximum"] = Size(controller._maxRenderSize),
            ["input"] = Size(controller._scaledRenderSize),
        };
    }

    private static Dictionary<string, object?>? Grass()
    {
        GPUIDetailManager? manager = SceneReferences.Instance?.gpuiDetailManager;
        if (manager == null || manager._prototypeDataArray == null)
        {
            return null;
        }
        List<GPUIDetailPrototypeData> plants = manager._prototypeDataArray.Where(plant => plant != null).ToList();
        return new Dictionary<string, object?>
        {
            ["drawnUpTo"] = Math.Round(manager.detailObjectDistance, 1),
            ["plants"] = plants.Count,
            ["thinning"] = plants.Count(plant => plant.isUseDensityReduction),
            ["thinningFrom"] = string.Join(" ", plants.Select(plant => Math.Round(plant.densityReduceDistance, 1)).Distinct()),
        };
    }

    private static string Size(Vector2Int size) => $"{size.x}x{size.y}";

    private static double? Rounded(float? value) => value == null ? null : Math.Round(value.Value, 4);
}
