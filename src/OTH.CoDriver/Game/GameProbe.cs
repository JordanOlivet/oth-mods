using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using FunCore.Managers;
using OTH.CoDriver.Core;
using OTH.Shared;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OTH.CoDriver.Game;

/// <summary>The running game as the commands see it.</summary>
internal sealed class GameProbe : IGameProbe
{
    private readonly FrameRate frameRate;
    private readonly UpdateCost cost;
    private readonly FrameRecorder recorder;
    private readonly ManualLogSource log;
    private DateTimeOffset recordingStartedAt;

    public GameProbe(FrameRate frameRate, UpdateCost cost, FrameRecorder recorder, ManualLogSource log)
    {
        this.frameRate = frameRate;
        this.cost = cost;
        this.recorder = recorder;
        this.log = log;
    }

    public IReadOnlyDictionary<string, object?> State()
    {
        GameStateManager? manager = HybridSingleton<GameStateManager>.Instance;
        // PeekState throws on an empty stack, as it is while the game starts.
        var top = manager?.gameStateMachine?.stateStack?.Count > 0 ? manager.PeekState() : null;
        StateMerchantMenu? merchant = top?.TryCast<StateMerchantMenu>();
        return new Dictionary<string, object?>
        {
            ["scene"] = SceneManager.GetActiveScene().name,
            ["frame"] = Time.frameCount,
            ["fps"] = Math.Round(frameRate.PerSecond, 1),
            ["screen"] = new Dictionary<string, object?> { ["width"] = Screen.width, ["height"] = Screen.height },
            ["topState"] = top?.GetIl2CppType().Name,
            ["merchant"] = Merchant(merchant),
            ["environment"] = EnvironmentControl.State(log),
            ["benchmarkRunning"] = BenchmarkRunning(),
            ["codriver"] = new Dictionary<string, object?>
            {
                ["updateFrames"] = cost.Frames,
                ["updateMeanMs"] = Math.Round(cost.MeanMilliseconds, 3),
                ["updateWorstMs"] = Math.Round(cost.WorstMilliseconds, 3),
            },
        };
    }

    // The game's own benchmark, armed by its -benchmark arguments: its camera follows a path once this is true.
    private static bool BenchmarkRunning()
    {
        var tool = UnityEngine.Object.FindObjectOfType<FPSBenchmarkTool>();
        return tool != null && tool.runningPlayableDirector != null;
    }

    // The mechanic menu while it is the top state; "open" is false under a popup or once it closed.
    private static Dictionary<string, object?> Merchant(StateMerchantMenu? menu)
    {
        if (menu == null || menu.merchantMenuUIContext == null)
        {
            return new Dictionary<string, object?> { ["open"] = false };
        }
        return new Dictionary<string, object?>
        {
            ["open"] = true,
            ["context"] = menu.merchantMenuUIContext.name,
            ["subMenu"] = menu.currentSubMenu.ToString(),
            ["garage"] = menu.isGarage,
            ["focused"] = menu.IsInFocus,
        };
    }

    /// <summary>Whether a <c>quit</c> command asked the game to quit.</summary>
    public bool QuitAsked { get; private set; }

    public IReadOnlyDictionary<string, object?> Ui(UiPath path) => UiDump.Of(path);

    public IReadOnlyDictionary<string, object?> Click(UiPath path) => UiClick.On(path);

    public void Quit() => QuitAsked = true;

    public IReadOnlyDictionary<string, object?> PressKey(string keyName) => KeyPress.Press(keyName);

    public void ReleaseKey(string keyName) => KeyPress.Release(keyName);

    public IReadOnlyDictionary<string, object?> TypeText(string text) => KeyPress.Type(text);

    public IReadOnlyDictionary<string, object?> PressMouse(UiPath path, double across) => MousePress.Press(path, across, 1f);

    public IReadOnlyDictionary<string, object?> MoveMouse(UiPath path) => MousePress.Press(path, 0.5, 0f);

    public void ReleaseMouse() => MousePress.Release();

    public IReadOnlyDictionary<string, object?> AddPad(string layout) => PadPress.Add(layout);

    public IReadOnlyDictionary<string, object?> PressPadButton(string button) => PadPress.Press(button);

    public void ReleasePadButton(string button) => PadPress.Release(button);

    public IReadOnlyDictionary<string, object?> SetWeather(string profileName) => EnvironmentControl.SetWeather(profileName);

    public IReadOnlyDictionary<string, object?> SetTime(int hours) => EnvironmentControl.SetTime(hours);

    public IReadOnlyDictionary<string, object?> ApplyGraphics(string option, int level)
    {
        GraphicsSettingsState settings = UnityEngine.Object.FindObjectOfType<FPSBenchmarkTool>()?.graphicsSettingsState
            ?? throw new InvalidOperationException("the graphics options are reached through the game's benchmark, which does not run");
        MethodInfo apply = typeof(GraphicsSettingsState).GetMethod("Apply" + option, [typeof(int)])
            ?? throw new InvalidOperationException($"the game has no graphics option {option}");
        apply.Invoke(settings, [level]);
        return new Dictionary<string, object?> { ["option"] = option, ["level"] = level };
    }

    public void StartFrames()
    {
        recordingStartedAt = DateTimeOffset.UtcNow;
        recorder.Start();
    }

    public IReadOnlyDictionary<string, object?> StopFrames(string path)
    {
        DateTimeOffset endedAt = DateTimeOffset.UtcNow;
        IReadOnlyList<double> milliseconds = recorder.Stop();
        File.WriteAllLines(path, milliseconds.Select(time => time.ToString("0.####", CultureInfo.InvariantCulture)));
        log.LogInfo($"{milliseconds.Count} frame times written to {path}");
        return new Dictionary<string, object?>
        {
            ["frames"] = milliseconds.Count,
            ["path"] = path,
            ["startedAt"] = recordingStartedAt.ToUnixTimeMilliseconds() / 1000.0,
            ["endedAt"] = endedAt.ToUnixTimeMilliseconds() / 1000.0,
        };
    }

    public void StartScreenshot(string path)
    {
        File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
    }

    public bool ScreenshotWritten(string path)
    {
        if (!File.Exists(path))
        {
            return false;
        }
        try
        {
            // Unity writes the file after the frame ends: until it closes it, it cannot be opened alone.
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.None);
            return stream.Length > 0;
        }
        catch (IOException)
        {
            return false;
        }
    }
}
