using System;
using System.Diagnostics;
using System.Linq;
using BepInEx.Logging;
using OTH.Shared;
using UnityEngine;

namespace OTH.PerformanceTuning.Game;

/// <summary>
/// The clock of the mod: once a second, the two values the game changes a few times per session at most are checked, and
/// a setting moved in the panel is applied. A check that fails is given up for the session.
/// </summary>
internal sealed class TuningFrame
{
    private const string OriginalMod = "OTHPerfFix";
    private const double CheckSeconds = 1;
    private const double FirstCostLogSeconds = 60;
    private const double CostLogSeconds = 300;

    private readonly ResolutionTuning resolution;
    private readonly ManualLogSource log;
    private readonly UpdateCost cost = new();
    private Action? lodBias;
    private Action? grass;
    private bool started;
    private double nextCheck;
    private double nextCostLog = FirstCostLogSeconds;

    public TuningFrame(ResolutionTuning resolution, LodBiasTuning lodBias, GrassTuning grass, ManualLogSource log)
    {
        this.resolution = resolution;
        this.lodBias = lodBias.Check;
        this.grass = grass.Check;
        this.log = log;
    }

    public void Update()
    {
        long start = Stopwatch.GetTimestamp();
        double now = Time.realtimeSinceStartupAsDouble;
        if (!started)
        {
            started = true;
            Start();
        }
        if (now >= nextCheck)
        {
            nextCheck = now + CheckSeconds;
            Run(ref lodBias, "LOD bias");
            Run(ref grass, "Full grass distance");
        }
        cost.Add((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency);
        if (now >= nextCostLog)
        {
            nextCostLog = now + CostLogSeconds;
            log.LogInfo($"Update cost: {cost.Summarize()}; upscaler hook: {resolution.Cost.Summarize()}");
        }
    }

    // At the first frame every mod is loaded, whatever their order.
    private void Start()
    {
        if (AppDomain.CurrentDomain.GetAssemblies().Any(assembly => assembly.GetName().Name == OriginalMod))
        {
            lodBias = null;
            grass = null;
            log.LogWarning($"Performance Fixes ({OriginalMod}.dll) is loaded and sets the same values: this mod does nothing. Turn one of the two off, then restart the game.");
            return;
        }
        resolution.Enabled = true;
    }

    private void Run(ref Action? check, string name)
    {
        try
        {
            check?.Invoke();
        }
        catch (Exception exception)
        {
            check = null;
            log.LogWarning($"{name}: off for this session after an error: {exception}");
        }
    }
}
