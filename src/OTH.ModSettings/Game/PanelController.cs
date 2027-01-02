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
internal sealed class PanelController(ModReader reader, MenuSettings settings, SettingsMenuButton settingsButton, PauseMenuButton pauseButton, ManualLogSource log, WarnOnce warnings)
{
    private const string EraseKey = "Backspace";

    private readonly PanelState state = new();
    private readonly PanelInput input = new();
    private readonly PanelMouse mouse = new();
    private readonly TextKeys textKeys = new();
    private readonly InputTap tap = new(warnings);
    private readonly GameHold game = new(log);
    private readonly PendingSaves saves = new((file, exception) => log.LogWarning($"{file} could not be saved, the change is lost when the game quits: {exception.Message}"));
    private readonly Dictionary<Setting, string> changed = [];
    private PanelView? view;
    private Texts texts = new(Language.English);
    private bool padHints;
    private bool pressedInMenu;
    private bool settingsButtonFailed;
    private bool pauseButtonFailed;

    public bool IsOpen { get; private set; }

    public void Tick(double nowSeconds)
    {
        saves.Tick(nowSeconds);
        bool toggled = KeyCombination.Parse(settings.OpenKey.Value) is { } keys && PanelInput.Pressed(keys);
        if (!IsOpen)
        {
            game.Tick();
            // What was held when the panel closed is still to come up.
            tap.Keep(false);
            TickButton("settings", ref settingsButtonFailed, () => settingsButton.Tick(nowSeconds, texts.Mods, () => pressedInMenu = true));
            TickButton("pause", ref pauseButtonFailed, () => pauseButton.Tick(nowSeconds, texts.Mods, () => pressedInMenu = true));
            bool wanted = pressedInMenu || (toggled && GameHold.CanOpen);
            // Before the panel opens: a failure there must not be tried again at each frame.
            pressedInMenu = false;
            if (wanted)
            {
                Open();
            }

            return;
        }

        // While a value is typed or a key waited for, the opening key may be a part of it.
        if ((toggled && state.Line is null && state.Capturing is null) || game.Moved)
        {
            Close();
            return;
        }

        game.Silence();
        view!.HoldSelection();
        bool redraw = false;
        bool close = false;
        if (tap.Failed && (state.Line is not null || state.Capturing is not null))
        {
            Take(state.Apply(PanelAction.Back));
        }
        else if (state.Line is { } typed)
        {
            List<string> pressed = tap.TakePressed();
            redraw = textKeys.Edit(typed, pressed.Contains(EraseKey), tap.IsHeld(EraseKey));
            if (redraw)
            {
                state.LineChanged();
            }

            foreach (PanelAction end in pressed.Select(ControlCapture.EndOfTyping).OfType<PanelAction>().Take(1))
            {
                Take(state.Apply(end));
            }
        }
        else if (state.Capturing is not null)
        {
            foreach (string control in tap.TakePressed().TakeWhile(_ => state.Capturing is not null))
            {
                Take(ControlCapture.Capture(state, control, tap.IsHeld));
            }
        }
        else
        {
            foreach (PanelAction action in input.Poll(nowSeconds))
            {
                Take(state.Apply(PanelInput.PadUsed ? action : state.FromKeyboard(action)));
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

        textKeys.Listen(state.Line is not null);
        KeepInput(state.Line is not null || state.Capturing is not null);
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

            if (effect.FavoritesChanged)
            {
                PluginEntry kept = reader.Entry(settings.Favorites);
                kept.Value = state.Favorites.ToString();
                saves.Changed(kept.File, nowSeconds);
                log.LogInfo($"Favorites kept: {state.Favorites.Count}");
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

    /// <summary>Writes what is not yet, as the game quits with the panel open or just closed.</summary>
    public void Flush() => saves.Flush();

    // A game update that removes a member a button names makes its Tick throw at each call: the key must still open the panel
    // (ADR-019).
    private void TickButton(string menu, ref bool failed, Action tick)
    {
        if (failed)
        {
            return;
        }

        try
        {
            tick();
        }
        catch (Exception exception)
        {
            failed = true;
            log.LogWarning($"No Mods button in the {menu} menu until the game restarts, the panel's key still opens the panel: {exception}");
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
            new ControlLabels(LayoutName, HintBar.IsPlayStation(Gamepad.current)));
        List<ModPage> pages = reader.Read(texts);
        long modsRead = Stopwatch.GetTimestamp();
        List<KeyUse> gameKeys = GameKeys.Read(texts, warnings);
        state.Open(pages, texts, gameKeys, Favorites.Parse(settings.Favorites.Value));
        long keysRead = Stopwatch.GetTimestamp();
        game.Take();
        IsOpen = true;
        input.Listen();
        mouse.Begin();
        view.SetVisible(true);
        Draw();
        log.LogInfo($"Panel ready: objects {Milliseconds(start, viewMade)} ms, mods read {Milliseconds(viewMade, modsRead)} ms, {gameKeys.Count} keys of the game read {Milliseconds(modsRead, keysRead)} ms, drawn {Milliseconds(keysRead, Stopwatch.GetTimestamp())} ms");
    }

    // The character the player's layout gives a key; null when there is no keyboard.
    private static string? LayoutName(string key) =>
        Keyboard.current is { } keyboard && Enum.TryParse(key, out Key code) ? keyboard[code].displayName : null;

    private static long Milliseconds(long from, long to) => (to - from) * 1000 / Stopwatch.Frequency;

    private void Close()
    {
        IsOpen = false;
        try
        {
            input.Stop();
            textKeys.Listen(false);
            KeepInput(false);
            view!.SetVisible(false);
        }
        finally
        {
            game.GiveBack();
        }

        saves.Flush();
        foreach ((Setting setting, string name) in changed.Where(pair => pair.Key.IsChanged))
        {
            log.LogInfo($"Changed {name}: {setting.Before} -> {setting.Value}");
        }

        changed.Clear();
        log.LogInfo($"Panel closed, cursor visible {UnityEngine.Cursor.visible}");
    }

    private void KeepInput(bool keep)
    {
        tap.Keep(keep);
        if (keep)
        {
            // The press that ends the wait must not also act on the list.
            input.Begin();
        }
    }

    private void Draw()
    {
        padHints = PanelInput.PadUsed;
        view!.Show(state, texts, Hints.For(state, padHints, texts));
    }
}
