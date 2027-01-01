using System;
using BepInEx.Logging;
using FunCore.Managers;
using OTH.GarageStatistics.Core;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The card through one visit of the mechanic menu (spec 4.1): built when the menu opens, shown while the menu is
/// the top state with focus, rebuilt when something marks it out of date, destroyed when the menu closes. While it
/// shows, its keys and pad buttons are read (4.11), and the center-of-gravity marker drawn over the live car (4.12).
/// </summary>
internal sealed class CardController(
    CardSource source, CarIcons icons, GarageSettings settings, CardControls controls, CogMarker marker, ManualLogSource log, WarnOnce warnings)
{
    private const double TopStateRetrySeconds = 1;
    private const double PartChangeRefreshSeconds = 1.5;
    private const double PartChangeRefreshEverySeconds = 0.25;

    private StateMerchantMenu? menu;
    private bool contextSeen;
    private bool focused;
    private bool wasTop;
    private double topCheckBlockedUntil;
    private UIMerchantButtonSelector? highlighted;
    private bool highlightLost;
    private IntPtr pendingMenu;
    private UIMerchantButtonSelector? pendingHighlight;
    private bool partChanged;
    private double partRefreshUntil;
    private double nextPartRefresh;
    private CardView? view;
    private CardModel? model;
    private MarkerTarget? markerTarget;
    private string? listedCarId;
    private bool dirty;
    private double? retryAt;
    private bool failedThisVisit;
    private bool shown;
    private string lastShown = "";

    public bool MenuOpen => menu is not null;

    public void Opened(StateMerchantMenu opened)
    {
        if (menu is not null)
        {
            Close();
        }

        menu = opened;
        focused = true;
        dirty = true;
        controls.Open();
        if (pendingMenu == opened.Pointer)
        {
            highlighted = pendingHighlight;
        }

        pendingMenu = IntPtr.Zero;
        pendingHighlight = null;
    }

    public void Closed(StateMerchantMenu closed)
    {
        if (IsTracked(closed))
        {
            Close();
        }
    }

    public void FocusChanged(StateUIPoppableState state, bool focus)
    {
        if (IsTracked(state))
        {
            focused = focus;
            dirty = true;
        }
    }

    public void Changed(StateMerchantMenu changed)
    {
        if (IsTracked(changed))
        {
            dirty = true;
        }
    }

    /// <summary>A setting changed, in a settings panel that can stand over the menu: the card shows it at once.</summary>
    public void SettingChanged() => dirty |= menu is not null;

    public void Highlighted(StateMerchantMenu changed, UIMerchantButtonSelector button)
    {
        if (IsTracked(changed))
        {
            highlighted = button;
            highlightLost = false;
            dirty = true;
        }
        else if (menu is null)
        {
            // The menu highlights its first button inside Open(), before the Open postfix tracks it.
            pendingMenu = changed.Pointer;
            pendingHighlight = button;
        }
    }

    public void Unhighlighted(StateMerchantMenu changed, UIMerchantButtonSelector button)
    {
        if (IsTracked(changed) && highlighted is not null && highlighted.Pointer == button.Pointer)
        {
            // Where the selection goes is known once the event system is done: the next frame tells.
            highlightLost = true;
        }
        else if (pendingMenu == changed.Pointer && pendingHighlight?.Pointer == button.Pointer)
        {
            pendingMenu = IntPtr.Zero;
            pendingHighlight = null;
        }
    }

    /// <summary>A part was bought or mounted: the card rebuilds now, then every 0.25 s for 1.5 s (F14).</summary>
    public void PartChanged(StateMerchantMenu changed)
    {
        if (IsTracked(changed))
        {
            partChanged = true;
            dirty = true;
        }
    }

    /// <summary>The frame's work while a menu is open: the visibility tests, and the rebuild when one is due.</summary>
    public void Tick(double nowSeconds)
    {
        if (menu is null)
        {
            return;
        }

        ContextUIMerchantMenu? context = menu.merchantMenuUIContext;
        if (context == null)
        {
            if (contextSeen)
            {
                Close();
            }

            return;
        }

        contextSeen = true;
        if (highlightLost && !SelectionIsOutside(context))
        {
            highlightLost = false;
            highlighted = null;
            dirty = true;
        }

        bool top = IsTop(nowSeconds);
        if (top && !wasTop)
        {
            focused = true;
            dirty = true;
        }

        wasTop = top;
        if (partChanged)
        {
            partChanged = false;
            partRefreshUntil = nowSeconds + PartChangeRefreshSeconds;
            nextPartRefresh = nowSeconds + PartChangeRefreshEverySeconds;
        }
        else if (nowSeconds < partRefreshUntil && nowSeconds >= nextPartRefresh)
        {
            nextPartRefresh = nowSeconds + PartChangeRefreshEverySeconds;
            dirty = true;
        }

        bool wanted = settings.Enabled.Value && top && focused && !failedThisVisit;
        if (wanted && model is not null)
        {
            if (!shown)
            {
                controls.Appeared();
            }

            dirty |= controls.Tick(context, nowSeconds, listedCarId);
        }

        if (wanted && (dirty || retryAt <= nowSeconds))
        {
            Rebuild(context, nowSeconds);
        }

        shown = wanted && model is not null;
        view?.SetVisible(shown);
    }

    /// <summary>Draws or hides the CoG marker, after the game's cameras moved this frame.</summary>
    public void LateTick(double nowSeconds)
    {
        if (menu is null)
        {
            return;
        }

        if (view is not null && markerTarget is not null && shown && controls.MarkerOn)
        {
            marker.Tick(nowSeconds, markerTarget, menu!.dummyChosenCarGameObject, model!.Driving.Schematic, model.Texts, view);
        }
        else
        {
            marker.Hide();
        }
    }

    /// <summary>Destroys the card and forgets the visit: the menu closed, or the mod turned itself off.</summary>
    public void Close()
    {
        // The card and the marker go first: the marker's overlay sits at the scene's root, not under the menu, and
        // would stay on screen if writing the settings failed.
        view?.Destroy();
        view = null;
        model = null;
        markerTarget = null;
        marker.Close();
        try
        {
            if (menu is not null)
            {
                controls.Close();
            }
        }
        finally
        {
            // The visit is forgotten even when writing the settings throws: the guard then turns the mod off.
            menu = null;
            highlighted = null;
            listedCarId = null;
            highlightLost = contextSeen = wasTop = dirty = failedThisVisit = partChanged = shown = false;
            partRefreshUntil = 0;
            retryAt = null;
            lastShown = "";
        }
    }

    // A panel drawn over the menu, such as OTH.ModSettings', takes the selection and gives it back when it closes: the card
    // stays meanwhile on what the player had highlighted.
    private static bool SelectionIsOutside(ContextUIMerchantMenu context)
    {
        EventSystem? events = EventSystem.current;
        GameObject? selected = events == null ? null : events.currentSelectedGameObject;
        return selected != null && !selected.transform.IsChildOf(context.transform);
    }

    private void Rebuild(ContextUIMerchantMenu context, double nowSeconds)
    {
        dirty = false;
        retryAt = null;
        CardBuild build;
        try
        {
            build = source.Build(menu!, highlighted, controls.CompareId, controls.Tab);
            listedCarId = build.ListedCarId;
            markerTarget = build.Model is null ? null : build.Marker;
            controls.LiveCarShown = markerTarget is not null;
            model = build.Model is null ? null : build.Model with { Hints = controls.Hints(listedCarId, build.Model.Texts) };
            if (build.RetrySeconds is { } retry)
            {
                retryAt = nowSeconds + retry;
            }
        }
        catch (Exception exception)
        {
            Fail($"The stats card failed ({exception.GetType().Name}: {exception.Message}); it stays off until the menu is reopened\n{exception.StackTrace}");
            return;
        }

        if (model is null)
        {
            Report($"Card hidden: {build.Description}");
            return;
        }

        try
        {
            view ??= CardView.Create(context, controls.Sprite, icons, log, warnings);
            view.Show(model);
        }
        catch (Exception exception)
        {
            Fail($"The stats card could not be created ({exception.GetType().Name}: {exception.Message}); it stays off until the menu is reopened\n{exception.StackTrace}");
            return;
        }

        Report($"Card shows {model.CarName} ({build.Description}): PI {model.PerformanceIndex} {model.ClassLetter}, bars "
            + $"{string.Join("/", Array.ConvertAll([.. model.Bars], bar => bar.Value))}"
            + (model.DamagePercent is { } damage ? $", damage {damage}%" : "")
            + (model.PreviewPerformanceIndex is { } preview ? $", preview PI {preview} {model.PreviewClassLetter}, bars "
                + string.Join("/", Array.ConvertAll([.. model.Bars], bar => bar.Preview ?? bar.Value)) : "")
            + (model.EffectUnknown ? ", effect unknown" : "")
            + (model.Compare is { } compared ? $", compared with {compared.Name} PI {compared.PerformanceIndex} {compared.ClassLetter}" : "")
            + (model.IsComparedCar ? ", the compared car" : "")
            + (model.Tab == CardTab.Performance ? "" : $", {model.Tab} tab"));
    }

    private void Fail(string warning)
    {
        failedThisVisit = true;
        model = null;
        markerTarget = null;
        view?.Destroy();
        view = null;
        log.LogWarning(warning);
    }

    // One line per change of what the card shows: the proof it ran, without a line per rebuild.
    private void Report(string line)
    {
        if (line != lastShown)
        {
            lastShown = line;
            log.LogInfo(line);
        }
    }

    private bool IsTop(double nowSeconds)
    {
        if (nowSeconds < topCheckBlockedUntil)
        {
            return false;
        }

        try
        {
            GameStateManager? manager = HybridSingleton<GameStateManager>.Instance;
            // PeekState throws on an empty stack.
            var top = manager?.gameStateMachine?.stateStack?.Count > 0 ? manager.PeekState() : null;
            return top is not null && top.Pointer == menu!.Pointer;
        }
        catch (Exception exception)
        {
            warnings.Warn($"Mechanic menu: the top game state could not be read ({exception.GetType().Name}: {exception.Message}); the card hides and looks again in 1 s");
            topCheckBlockedUntil = nowSeconds + TopStateRetrySeconds;
            return false;
        }
    }

    private bool IsTracked(Il2CppSystem.Object state) => menu is not null && state.Pointer == menu.Pointer;
}
