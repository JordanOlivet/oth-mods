using System;
using System.Diagnostics;
using BepInEx.Logging;
using OTH.CoDriver.Core;
using OTH.Shared;
using UnityEngine;

namespace OTH.CoDriver.Game;

/// <summary>What the per-frame component does: poll the inbox, run the commands, write the replies, time itself.</summary>
internal sealed class Driver
{
    private const double InboxPollSeconds = 0.25;
    private const double CostLogSeconds = 300;

    private readonly ManualLogSource log;
    private readonly Mailbox mailbox;
    private readonly GameProbe probe;
    private readonly Runner runner;
    private readonly FrameRate frameRate = new();
    private readonly UpdateCost cost = new();
    private readonly FrameRecorder recorder = new();
    private double nextPoll;
    private double nextCostLog = CostLogSeconds;

    public Driver(Mailbox mailbox, ManualLogSource log)
    {
        this.mailbox = mailbox;
        this.log = log;
        probe = new GameProbe(frameRate, cost, recorder, log);
        runner = new Runner(probe, mailbox.ShotsFolder, OperatingSystem.IsWindows());
    }

    public void Update()
    {
        long start = Stopwatch.GetTimestamp();
        double now = Time.realtimeSinceStartupAsDouble;
        frameRate.AddFrame(Time.unscaledDeltaTime);
        recorder.AddFrame(Time.unscaledDeltaTime);
        if (now >= nextPoll)
        {
            nextPoll = now + InboxPollSeconds;
            foreach ((string file, string[] lines) in mailbox.Take())
            {
                runner.Enqueue(file, lines);
                log.LogInfo($"Command file {file} taken, {runner.Pending} command(s) pending");
            }
        }
        if (runner.Pending > 0)
        {
            foreach ((Command command, Reply reply) in runner.Tick(now))
            {
                mailbox.Write(reply.ToJsonLine(command));
                if (!reply.Ok)
                {
                    log.LogWarning($"{command.File}:{command.Line} \"{command.Text}\" failed: {reply.Error}");
                }
            }
        }
        if (probe.QuitAsked)
        {
            // After the replies: the script reads its answer to quit before the process ends.
            log.LogInfo("Quitting the game, as a quit command asked");
            Application.Quit();
        }
        cost.Add((Stopwatch.GetTimestamp() - start) * 1000.0 / Stopwatch.Frequency);
        if (now >= nextCostLog)
        {
            nextCostLog = now + CostLogSeconds;
            log.LogInfo($"Update cost over the last {CostLogSeconds:0} s: {cost.Summarize()}");
        }
    }
}
