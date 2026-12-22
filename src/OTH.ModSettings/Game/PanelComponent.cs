using System;
using System.Diagnostics;
using BepInEx.Logging;
using Il2CppInterop.Runtime.Attributes;
using OTH.Shared;
using UnityEngine;

namespace OTH.ModSettings.Game;

/// <summary>
/// The mod's per-frame work, timed with the panel open and closed (the hot path of <c>CLAUDE.md</c>). An error closes the
/// panel, so the game gets its input back, and is logged once.
/// </summary>
internal sealed class PanelFrame(PanelController controller, ManualLogSource log, WarnOnce warnings)
{
    private const double ClosedReportSeconds = 300;

    private readonly UpdateCost open = new();
    private readonly UpdateCost closed = new();
    private double nextClosedReport = ClosedReportSeconds;

    public void Quit() => controller.Flush();

    public void Update()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        bool wasOpen = controller.IsOpen;
        long start = Stopwatch.GetTimestamp();
        try
        {
            controller.Tick(now);
        }
        catch (Exception exception)
        {
            warnings.Warn($"The settings panel failed and closed: {exception}");
            controller.Abandon();
        }

        double elapsedMs = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
        if (wasOpen || controller.IsOpen)
        {
            open.Add(elapsedMs);
            if (!controller.IsOpen)
            {
                log.LogInfo($"Update cost with the panel open: {open.Summarize()}");
            }

            return;
        }

        closed.Add(elapsedMs);
        if (now >= nextClosedReport)
        {
            nextClosedReport = now + ClosedReportSeconds;
            log.LogInfo($"Update cost with the panel closed over the last {ClosedReportSeconds:0} s: {closed.Summarize()}");
        }
    }
}

/// <summary>The component Unity calls each frame, which hands the frame to the mod.</summary>
internal sealed class PanelComponent : MonoBehaviour
{
    // Il2Cpp creates the native object and hands its pointer here.
    public PanelComponent(IntPtr handle)
        : base(handle)
    {
    }

    // A managed type Il2Cpp cannot hold: hidden, or the injection warns at load.
    [HideFromIl2Cpp]
    public PanelFrame? Frame { get; set; }

    private void Update()
    {
        Frame?.Update();
    }

    private void OnApplicationQuit()
    {
        Frame?.Quit();
    }
}
