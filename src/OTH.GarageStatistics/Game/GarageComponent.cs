using System;
using System.Diagnostics;
using BepInEx.Logging;
using Il2CppInterop.Runtime.Attributes;
using OTH.GarageStatistics.Core;
using UnityEngine;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The mod's per-frame work: the card controller's tick, under the guard, timed in and out of the menu (the hot
/// path of <c>CLAUDE.md</c>).
/// </summary>
internal sealed class GarageFrame(CardController controller, ModGuard guard, ManualLogSource log)
{
    private const double OutsideReportSeconds = 300;

    private readonly UpdateCost inMenu = new();
    private readonly UpdateCost outsideMenu = new();
    private double nextOutsideReport = OutsideReportSeconds;
    private bool wasOpen;

    public void Update()
    {
        double now = Time.realtimeSinceStartupAsDouble;
        // The menu closes in a hook, between two frames: the first frame after it reports the visit.
        bool open = controller.MenuOpen;
        if (wasOpen && !open)
        {
            log.LogInfo($"Update cost in the mechanic menu: {inMenu.Summarize()}");
        }

        wasOpen = open;
        long start = Stopwatch.GetTimestamp();
        guard.Run("the card's frame", () => controller.Tick(now));
        double elapsedMs = (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;

        if (open)
        {
            inMenu.Add(elapsedMs);
        }
        else
        {
            outsideMenu.Add(elapsedMs);
            if (now >= nextOutsideReport)
            {
                nextOutsideReport = now + OutsideReportSeconds;
                log.LogInfo($"Update cost outside the mechanic menu over the last {OutsideReportSeconds:0} s: {outsideMenu.Summarize()}");
            }
        }
    }
}

/// <summary>The component Unity calls each frame, which hands the frame to the mod.</summary>
internal sealed class GarageComponent : MonoBehaviour
{
    // Il2Cpp creates the native object and hands its pointer here.
    public GarageComponent(IntPtr handle)
        : base(handle)
    {
    }

    // A managed type Il2Cpp cannot hold: hidden, or the injection warns at load.
    [HideFromIl2Cpp]
    public GarageFrame? Frame { get; set; }

    private void Update()
    {
        Frame?.Update();
    }
}
