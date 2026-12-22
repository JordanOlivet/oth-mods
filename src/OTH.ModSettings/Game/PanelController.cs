using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BepInEx.Logging;
using OTH.ModSettings.Core;
using UnityEngine.Localization.Settings;

namespace OTH.ModSettings.Game;

/// <summary>Opens and closes the panel, plays the player's actions on it, and saves what they change.</summary>
internal sealed class PanelController(ModReader reader, MenuSettings settings, SettingsMenuButton button, ManualLogSource log, WarnOnce warnings)
{
    private readonly PanelState state = new();
    private readonly PanelInput input = new();
    private readonly GameHold game = new(log);
    private readonly PendingSaves saves = new((file, exception) => log.LogWarning($"{file} could not be saved, the change is lost when the game quits: {exception.Message}"));
    private readonly Dictionary<Setting, string> changed = [];
    private PanelView? view;
    private Texts texts = new(Language.English);
    private bool padHints;
    private bool pressedInMenu;

    public bool IsOpen { get; private set; }

    public void Tick(double nowSeconds)
    {
        saves.Tick(nowSeconds);
        bool toggled = KeyCombination.Parse(settings.OpenKey.Value) is { } keys && PanelInput.Pressed(keys);
        if (!IsOpen)
        {
            game.Tick();
            button.Tick(nowSeconds, texts.Mods, () => pressedInMenu = true);
            if (pressedInMenu || (toggled && GameHold.CanOpen))
            {
                Open();
            }

            pressedInMenu = false;
            return;
        }

        if (toggled || game.Moved)
        {
            Close();
            return;
        }

        view!.HoldSelection();
        bool redraw = false;
        foreach (PanelAction action in input.Poll(nowSeconds))
        {
            PanelEffect effect = state.Apply(action);
            if (effect.Close)
            {
                Close();
                return;
            }

            if (effect.Changed is { } setting)
            {
                changed[setting] = $"{state.Mod!.Name}: {setting.Id}";
                saves.Changed(setting.File, nowSeconds);
            }

            redraw |= effect.Redraw;
        }

        if (redraw || PanelInput.PadUsed != padHints)
        {
            Draw();
        }
    }

    /// <summary>Closes the panel after an error, whatever state it is in.</summary>
    public void Abandon()
    {
        if (IsOpen)
        {
            Close();
        }
    }

    private void Open()
    {
        long start = Stopwatch.GetTimestamp();
        if (view is null)
        {
            if (PanelStyle.Read(warnings) is not { } style)
            {
                warnings.Warn("No font of the game is loaded yet: the panel cannot open");
                return;
            }

            view = new PanelView(style, warnings);
        }

        long viewMade = Stopwatch.GetTimestamp();
        texts = new Texts(Texts.FromCode(LocalizationSettings.SelectedLocale?.Identifier.Code));
        state.Open(reader.Read(texts), texts);
        long modsRead = Stopwatch.GetTimestamp();
        game.Take();
        IsOpen = true;
        input.Begin();
        view.SetVisible(true);
        Draw();
        log.LogInfo($"Panel ready: objects {Milliseconds(start, viewMade)} ms, mods read {Milliseconds(viewMade, modsRead)} ms, drawn {Milliseconds(modsRead, Stopwatch.GetTimestamp())} ms");
    }

    private static long Milliseconds(long from, long to) => (to - from) * 1000 / Stopwatch.Frequency;

    private void Close()
    {
        IsOpen = false;
        view!.SetVisible(false);
        game.GiveBack();
        saves.Flush();
        foreach ((Setting setting, string name) in changed.Where(pair => pair.Key.IsChanged))
        {
            log.LogInfo($"Changed {name}: {setting.Before} -> {setting.Value}");
        }

        changed.Clear();
        log.LogInfo("Panel closed");
    }

    private void Draw()
    {
        padHints = PanelInput.PadUsed;
        view!.Show(state, texts, Hints.For(state, padHints, texts));
    }
}
