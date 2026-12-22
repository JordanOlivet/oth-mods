using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using BepInEx.Logging;
using OTH.ModSettings.Core;
using UnityEngine.InputSystem;
using UnityEngine.Localization.Settings;

namespace OTH.ModSettings.Game;

/// <summary>Opens and closes the panel, plays the player's actions on it, and saves what they change.</summary>
internal sealed class PanelController(ModReader reader, MenuSettings settings, SettingsMenuButton button, ManualLogSource log, WarnOnce warnings)
{
    private readonly PanelState state = new();
    private readonly PanelInput input = new();
    private readonly PanelMouse mouse = new();
    private readonly TextKeys textKeys = new();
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

        // While a value is typed or a key waited for, the opening key may be a part of it.
        if ((toggled && state.Typing is null && state.Capturing is null) || game.Moved)
        {
            Close();
            return;
        }

        view!.HoldSelection();
        bool redraw = false;
        bool close = false;
        if (state.Typing is { } typed)
        {
            redraw = textKeys.Edit(typed);
            if (TextKeys.End() is { } end)
            {
                Take(state.Apply(end));
                // The press that ended the typing must not also act on the list.
                input.Begin();
            }
        }
        else if (state.Capturing is not null)
        {
            Take(ControlCapture.Poll(state));
            // The key captured must not also act on the list.
            input.Begin();
        }
        else
        {
            foreach (PanelAction action in input.Poll(nowSeconds))
            {
                Take(state.Apply(action));
            }
        }

        if (!close)
        {
            mouse.Poll(state, view, Take);
        }

        if (close)
        {
            Close();
            return;
        }

        textKeys.Listen(state.Typing is not null);
        if (redraw || PanelInput.PadUsed != padHints)
        {
            Draw();
        }

        void Take(PanelEffect effect)
        {
            close |= effect.Close;
            redraw |= effect.Redraw;
            foreach (Setting setting in effect.Changed ?? [])
            {
                changed[setting] = $"{state.OwnerOf(setting)}: {setting.Id}";
                saves.Changed(setting.File, nowSeconds);
            }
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
        texts = new Texts(
            Texts.FromCode(LocalizationSettings.SelectedLocale?.Identifier.Code),
            new ControlLabels(ControlCapture.LayoutName, HintBar.IsPlayStation(Gamepad.current)));
        List<ModPage> pages = reader.Read(texts);
        long modsRead = Stopwatch.GetTimestamp();
        List<KeyUse> gameKeys = GameKeys.Read(texts, warnings);
        state.Open(pages, texts, gameKeys);
        long keysRead = Stopwatch.GetTimestamp();
        game.Take();
        IsOpen = true;
        input.Begin();
        mouse.Begin();
        view.SetVisible(true);
        Draw();
        log.LogInfo($"Panel ready: objects {Milliseconds(start, viewMade)} ms, mods read {Milliseconds(viewMade, modsRead)} ms, {gameKeys.Count} keys of the game read {Milliseconds(modsRead, keysRead)} ms, drawn {Milliseconds(keysRead, Stopwatch.GetTimestamp())} ms");
    }

    private static long Milliseconds(long from, long to) => (to - from) * 1000 / Stopwatch.Frequency;

    private void Close()
    {
        IsOpen = false;
        textKeys.Listen(false);
        view!.SetVisible(false);
        game.GiveBack();
        saves.Flush();
        foreach ((Setting setting, string name) in changed.Where(pair => pair.Key.IsChanged))
        {
            log.LogInfo($"Changed {name}: {setting.Before} -> {setting.Value}");
        }

        changed.Clear();
        log.LogInfo($"Panel closed, cursor visible {UnityEngine.Cursor.visible}");
    }

    private void Draw()
    {
        padHints = PanelInput.PadUsed;
        view!.Show(state, texts, Hints.For(state, padHints, texts));
    }
}
