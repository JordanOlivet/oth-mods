using System;
using System.Diagnostics;
using BepInEx.Logging;
using Il2CppInterop.Runtime.Attributes;
using OTH.GarageStatistics.Core;
using OTH.Shared;
using UnityEngine;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The mod's per-frame work: the card controller's tick in <c>Update</c> and the CoG marker in <c>LateUpdate</c>, once
/// the game's cameras have moved (spec 8.2), under the guard, timed together in and out of the menu (the hot path of
/// <c>CLAUDE.md</c>).
/// </summary>
internal sealed class GarageFrame
{
    private const double OutsideReportSeconds = 300;

    private readonly CardController controller;
    private readonly ModGuard guard;
    private readonly ManualLogSource log;
    private readonly UpdateCost inMenu = new();
    private readonly UpdateCost outsideMenu = new();
    // Made once: a lambda capturing the frame's time would allocate on every frame of the hot path.
    private readonly Action tick;
    private readonly Action lateTick;
    private double now;
    private double updateMs;
    private double nextOutsideReport = OutsideReportSeconds;
    private bool wasOpen;

    public GarageFrame(CardController controller, ModGuard guard, ManualLogSource log)
    {
        this.controller = controller;
        this.guard = guard;
        this.log = log;
        tick = () => controller.Tick(now);
        lateTick = () => controller.LateTick(now);
    }

    public void Update()
    {
        now = Time.realtimeSinceStartupAsDouble;
        // The menu closes in a hook, between two frames: the first frame after it reports the visit.
        bool open = controller.MenuOpen;
        if (wasOpen && !open)
        {
            log.LogInfo($"Update cost in the mechanic menu: {inMenu.Summarize()}");
        }

        wasOpen = open;
        updateMs = Measure(tick);
    }

    public void LateUpdate()
    {
        double elapsedMs = updateMs + Measure(lateTick);
        if (wasOpen)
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

    private double Measure(Action work)
    {
        long start = Stopwatch.GetTimestamp();
        guard.Run("the card's frame", work);
        return (Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency;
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

    private void LateUpdate()
    {
        Frame?.LateUpdate();
    }
}
