using System;
using System.Collections.Generic;
using System.Diagnostics;
using BepInEx.Logging;
using OTH.PerformanceTuning.Core;
using OTH.Shared;
using TND.Upscaling.Framework;
using TND.Upscaling.Framework.URP;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace OTH.PerformanceTuning.Game;

/// <summary>
/// Gives the upscaler a smaller picture to start from. The framework writes the mode's ratio and size again at every
/// frame, so nothing is remembered, and nothing has to be put back.
/// </summary>
internal sealed class ResolutionTuning(TuningSettings settings, ManualLogSource log)
{
    // What was last logged for each camera, so that a change is logged and a frame is not.
    private readonly Dictionary<IntPtr, (UpscalerQuality Mode, Vector2Int Display, float Setting)> logged = new();
    private bool failed;

    /// <summary>Off until the first frame has made sure that the original mod does not run too.</summary>
    public bool Enabled { get; set; }

    public UpdateCost Cost { get; } = new();

    public void Apply(Camera camera)
    {
        if (!Enabled || failed)
        {
            return;
        }
        long start = Stopwatch.GetTimestamp();
        try
        {
            Scale(camera);
        }
        catch (Exception exception)
        {
            // An exception must not reach the game's rendering, nor come back at every frame.
            failed = true;
            log.LogWarning($"Internal resolution: off for this session after an error, the game keeps its own: {exception}");
        }
        Cost.Add((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency);
    }

    private void Scale(Camera camera)
    {
        UpscalerController_URP? controller = camera.GetComponent<UpscalerController_URP>();
        if (controller == null || !controller.enabled || controller._viewCount > 1)
        {
            // Only for a camera that was upscaled: the game has others that never are.
            if (logged.Remove(camera.Pointer))
            {
                log.LogInfo("Internal resolution: no effect, the upscaler is off or draws several views");
            }
            return;
        }
        UpscalerQuality mode = controller.qualityMode;
        // Off and Custom have no ratio of their own.
        float? share = mode is UpscalerQuality.Off or UpscalerQuality.Custom
            ? null
            : InternalResolution.Share(UpscalerController.GetScaleFactor(mode), settings.Resolution);
        Vector2Int before = controller._scaledRenderSize;
        if (share != null)
        {
            UniversalRenderPipelineAsset? pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline?.TryCast<UniversalRenderPipelineAsset>();
            if (pipeline == null)
            {
                return;
            }
            pipeline.renderScale = share.Value;
            // Read back: the pipeline may correct it, and the size it draws must be the one the upscaler is told.
            float kept = pipeline.renderScale;
            controller._scaledRenderSize = new Vector2Int(Side(camera.pixelWidth, kept), Side(camera.pixelHeight, kept));
        }
        LogChange(camera, mode, controller, before);
    }

    private static int Side(int pixels, float share) => Math.Max(1, (int)(pixels * share));

    private void LogChange(Camera camera, UpscalerQuality mode, UpscalerController_URP controller, Vector2Int before)
    {
        var now = (mode, controller._displaySize, settings.Resolution);
        if (logged.TryGetValue(camera.Pointer, out var last) && last == now)
        {
            return;
        }
        logged[camera.Pointer] = now;
        Vector2Int after = controller._scaledRenderSize;
        log.LogInfo(after == before
            ? $"Internal resolution: {mode} keeps the game's {before.x}x{before.y}"
            : $"Internal resolution: {mode} starts from {after.x}x{after.y}, the game's is {controller._maxRenderSize.x}x{controller._maxRenderSize.y}");
    }
}
