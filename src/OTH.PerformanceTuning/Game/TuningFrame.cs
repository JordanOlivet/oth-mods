using System;
using System.Diagnostics;
using System.Linq;
using BepInEx.Logging;
using OTH.PerformanceTuning.Core;
using OTH.Shared;
using UnityEngine;

namespace OTH.PerformanceTuning.Game;

/// <summary>
/// The clock of the mod: once a second, the two values the game changes a few times per session at most are checked, and
/// a setting moved in the panel is applied. A check that fails several times in a row is given up for the session.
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
    private readonly RetriedCheck[] checks;
    private bool started;
    private double nextCheck;
    private double nextCostLog = FirstCostLogSeconds;

    public TuningFrame(ResolutionTuning resolution, LodBiasTuning lodBias, GrassTuning grass, ManualLogSource log)
    {
        this.resolution = resolution;
        checks =
        [
            new RetriedCheck("LOD bias", lodBias.Check, log.LogWarning),
            new RetriedCheck("Full grass distance", grass.Check, log.LogWarning),
        ];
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
            foreach (RetriedCheck check in checks)
            {
                check.Run();
            }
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
            nextCheck = double.PositiveInfinity;
            log.LogWarning($"Performance Fixes ({OriginalMod}.dll) is loaded and sets the same values: this mod does nothing. Turn one of the two off, then restart the game.");
            return;
        }
        resolution.Enabled = true;
    }
}
