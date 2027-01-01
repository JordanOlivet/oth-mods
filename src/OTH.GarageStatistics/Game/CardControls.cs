using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using BepInEx.Logging;
using OTH.GarageStatistics.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The card's controls through the game session (spec 4.10, 4.11, F12): the tab and the comparison kept between menu
/// visits, the car compared with remembered in the settings, the keys and pad buttons read while the card shows, and
/// the footer's hints for the device used last.
/// </summary>
internal sealed class CardControls(GarageSettings settings, Catalog catalog, CardInput input, PadIcons icons, ManualLogSource log)
{
    private const string IconSeparator = ".";
    private const string PlayStationSet = "PS";
    private const string XboxSet = "XBOX";

    private readonly CardControlState state = new();
    private HintDevice loggedDevice = HintDevice.Keyboard;
    private bool saveFailureLogged;

    public CardTab Tab => state.Tab;

    /// <summary>The catalog id of the car compared with, null when not comparing.</summary>
    public string? CompareId => state.ActiveCompareId(CarIds);

    public bool MarkerOn => state.MarkerOn;

    public bool LiveCarShown { set => state.LiveCarShown = value; }

    private List<string> CarIds => [.. catalog.Cars.Select(car => car.Id)];

    /// <summary>A menu visit starts: the remembered compare car and marker are read again, and the icons looked for again.</summary>
    public void Open()
    {
        state.Remember(settings.LastCompareCarId.Value, settings.CogMarkerPinned.Value);
        icons.Reset();
    }

    /// <summary>The card appeared.</summary>
    public void Appeared() => input.Begin();

    /// <summary>The frame's input while the card shows; true when the card must be built again. <paramref name="listedCarId"/> is the car shown while the menu's car list is open.</summary>
    public bool Tick(ContextUIMerchantMenu context, double nowSeconds, string? listedCarId)
    {
        bool changed = icons.Search(context, nowSeconds);
        List<CardAction> actions = input.Poll(nowSeconds, out bool deviceChanged);
        if (actions.Count > 0)
        {
            List<string> carIds = CarIds;
            foreach (CardAction action in actions)
            {
                changed |= state.Apply(action, carIds, listedCarId);
                if (action == CardAction.ToggleMarker && state.LiveCarShown)
                {
                    log.LogInfo($"CoG marker turned {OnOff(state.MarkerOn)}");
                }
            }
        }

        if (deviceChanged && input.Device != loggedDevice)
        {
            loggedDevice = input.Device;
            log.LogInfo(input.Device == HintDevice.Keyboard ? "Card hints now for the keyboard" : $"Card hints now for the pad ({input.Device} set)");
        }

        return changed || deviceChanged;
    }

    /// <summary>The menu closed: the car compared with and the marker are written to the settings when they changed.</summary>
    public void Close()
    {
        bool changed = state.CompareId != settings.LastCompareCarId.Value || state.MarkerOn != settings.CogMarkerPinned.Value;
        string written = changed ? "written to the settings" : "already in the settings";
        if (changed)
        {
            // BepInEx saves the file at each value set: a file another program holds fails here (spec 5).
            try
            {
                settings.LastCompareCarId.Value = state.CompareId;
                settings.CogMarkerPinned.Value = state.MarkerOn;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                written = "not written";
                if (!saveFailureLogged)
                {
                    saveFailureLogged = true;
                    log.LogWarning($"The settings could not be saved ({exception.Message}); the marker and the compare car will not be remembered");
                }
            }
        }

        log.LogInfo($"Compare car at the menu's close: '{state.CompareId}', comparison {OnOff(state.Comparing)}, "
            + $"CoG marker {OnOff(state.MarkerOn)}, " + written);
    }

    /// <summary>The footer's hints for the device used last (spec 4.10); the compare hint says what a press does now.</summary>
    public IReadOnlyList<FooterHint> Hints(string? listedCarId, CardTexts texts)
    {
        CompareStep step = state.Step(CarIds, listedCarId);
        var hints = new List<FooterHint>();
        if (input.Device == HintDevice.Keyboard)
        {
            hints.Add(new("SwitchTab", KeyCap(input.TabKey), texts.SwitchTab));
            AddCompare(hints, KeyCap(input.CompareKey), step, texts);
            if (state.LiveCarShown)
            {
                hints.Add(new("CogMarker", KeyCap(input.CogMarkerKey), texts.CenterOfGravityMarker));
            }

            return hints;
        }

        bool playStation = input.Device == HintDevice.PlayStation;
        KeyCap tab = PadCap(input.PadTabControl, playStation);
        KeyCap compare = PadCap(input.PadCompareControl, playStation);
        hints.Add(new("SwitchTab", tab, texts.SwitchTab));
        if (state.LiveCarShown)
        {
            hints.Add(new("CogMarker", tab, texts.CenterOfGravityMarker, Held: true));
        }

        AddCompare(hints, compare, step, texts);
        if (step == CompareStep.Pin && state.Comparing)
        {
            hints.Add(new("CompareOff", compare, texts.StopComparing, Held: true));
        }

        return hints;
    }

    private static void AddCompare(List<FooterHint> hints, KeyCap cap, CompareStep step, CardTexts texts)
    {
        if (step != CompareStep.None)
        {
            hints.Add(new("Compare", cap, texts.CompareHint(step)));
        }
    }

    /// <summary>The sprite a footer icon names, null when the game's icons are not found.</summary>
    public Sprite? Sprite(string icon)
    {
        int split = icon.IndexOf(IconSeparator, System.StringComparison.Ordinal);
        return split < 0 ? null : icons.Sprite(icon[(split + 1)..], icon[..split] == PlayStationSet);
    }

    /// <summary>The controls line of the load (spec 8.1).</summary>
    public string Describe() =>
        $"Card controls - keyboard: tab {input.TabKey}, compare {input.CompareKey}, CoG marker {input.CogMarkerKey}; "
        + $"pad: {input.PadTabControl} tap = switch tab, hold = CoG marker; {input.PadCompareControl} tap = compare, hold ({input.HoldSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)} s) = compare off";

    private static string OnOff(bool on) => on ? "on" : "off";

    private static KeyCap KeyCap(Key key) =>
        new(ControlNames.KeyCap(key.ToString(), Keyboard.current?[key].displayName));

    private KeyCap PadCap(string control, bool playStation)
    {
        string text = ControlNames.PadButton(control, playStation);
        string iconName = ControlNames.PadIcon(control);
        Sprite? sprite = icons.Sprite(iconName, playStation);
        if (sprite is null)
        {
            return new KeyCap(text);
        }

        Rect rect = sprite.rect;
        return new KeyCap(text, (playStation ? PlayStationSet : XboxSet) + IconSeparator + iconName, rect.height > 0 ? rect.width / rect.height : 1);
    }
}
