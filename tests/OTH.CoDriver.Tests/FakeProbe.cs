using System;
using System.Collections.Generic;
using OTH.CoDriver.Core;

namespace OTH.CoDriver.Tests;

/// <summary>A game that records what the runner asks of it.</summary>
internal sealed class FakeProbe : IGameProbe
{
    public bool MerchantOpen { get; set; }

    public bool ShotWritten { get; set; }

    public string? ShotAsked { get; private set; }

    public string? LastUiName { get; private set; }

    public string? LastClicked { get; private set; }

    public string? ClickRefusal { get; set; }

    public Exception? StateFailure { get; set; }

    public bool QuitAsked { get; private set; }

    public string? PressedKey { get; private set; }

    public string? ReleasedKey { get; private set; }

    public string? KeyRefusal { get; set; }

    public IReadOnlyDictionary<string, object?> State()
    {
        if (StateFailure != null)
        {
            throw StateFailure;
        }
        return new Dictionary<string, object?>
        {
            ["scene"] = "Garage",
            ["merchant"] = new Dictionary<string, object?> { ["open"] = MerchantOpen },
        };
    }

    public IReadOnlyDictionary<string, object?> Ui(UiPath path)
    {
        LastUiName = path.Text;
        return new Dictionary<string, object?> { ["exists"] = true, ["active"] = true, ["text"] = "512" };
    }

    public void StartScreenshot(string path) => ShotAsked = path;

    public bool ScreenshotWritten(string path) => ShotWritten && path == ShotAsked;

    public IReadOnlyDictionary<string, object?> Graphics() => new Dictionary<string, object?> { ["lodBias"] = 2 };

    public string? GraphicsApplied { get; private set; }

    public IReadOnlyDictionary<string, object?> ApplyGraphics(string option, int level)
    {
        GraphicsApplied = $"{option} {level}";
        return new Dictionary<string, object?> { ["option"] = option };
    }

    public bool FramesStarted { get; private set; }

    public string? FramesWrittenTo { get; private set; }

    public void StartFrames() => FramesStarted = true;

    public IReadOnlyDictionary<string, object?> StopFrames(string path)
    {
        FramesWrittenTo = path;
        return new Dictionary<string, object?> { ["frames"] = 2 };
    }

    public IReadOnlyDictionary<string, object?> Click(UiPath path)
    {
        string objectName = path.Text;
        if (ClickRefusal != null)
        {
            throw new InvalidOperationException(ClickRefusal);
        }
        LastClicked = objectName;
        return new Dictionary<string, object?> { ["path"] = "Canvas/" + objectName, ["handler"] = "pointerClick" };
    }

    public void Quit() => QuitAsked = true;

    public IReadOnlyDictionary<string, object?> PressKey(string keyName)
    {
        if (KeyRefusal != null)
        {
            throw new InvalidOperationException(KeyRefusal);
        }
        PressedKey = keyName;
        return new Dictionary<string, object?> { ["control"] = "<Keyboard>/" + keyName.ToLowerInvariant() };
    }

    public void ReleaseKey(string keyName) => ReleasedKey = keyName;

    public string? Typed { get; private set; }

    public IReadOnlyDictionary<string, object?> TypeText(string text)
    {
        Typed = text;
        return new Dictionary<string, object?> { ["characters"] = text.Length };
    }

    public string? MousePressed { get; private set; }

    public bool MouseReleased { get; private set; }

    public IReadOnlyDictionary<string, object?> PressMouse(UiPath path, double across)
    {
        MousePressed = $"{across.ToString(System.Globalization.CultureInfo.InvariantCulture)} at {path.Text}";
        return new Dictionary<string, object?> { ["path"] = path.Text };
    }

    public IReadOnlyDictionary<string, object?> MoveMouse(UiPath path)
    {
        MousePressed = "over " + path.Text;
        return new Dictionary<string, object?> { ["path"] = path.Text };
    }

    public void ReleaseMouse() => MouseReleased = true;

    public List<string> AddedPads { get; } = [];

    public string? PressedButton { get; private set; }

    public string? ReleasedButton { get; private set; }

    public string? ButtonRefusal { get; set; }

    public IReadOnlyDictionary<string, object?> AddPad(string layout)
    {
        AddedPads.Add(layout);
        return new Dictionary<string, object?> { ["layout"] = layout };
    }

    public IReadOnlyDictionary<string, object?> PressPadButton(string button)
    {
        if (ButtonRefusal != null)
        {
            throw new InvalidOperationException(ButtonRefusal);
        }
        PressedButton = button;
        return new Dictionary<string, object?> { ["control"] = "/CoDriverPad/" + button };
    }

    public void ReleasePadButton(string button) => ReleasedButton = button;

    public string? WeatherSet { get; private set; }

    public int? HoursSet { get; private set; }

    public IReadOnlyDictionary<string, object?> SetWeather(string profileName)
    {
        WeatherSet = profileName;
        return new Dictionary<string, object?> { ["profile"] = profileName };
    }

    public IReadOnlyDictionary<string, object?> SetTime(int hours)
    {
        HoursSet = hours;
        return new Dictionary<string, object?> { ["hours"] = hours };
    }
}
