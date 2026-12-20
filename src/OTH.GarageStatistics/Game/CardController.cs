using System;
using BepInEx.Configuration;
using BepInEx.Logging;
using FunCore.Managers;
using OTH.GarageStatistics.Core;

namespace OTH.GarageStatistics.Game;

/// <summary>
/// The card through one visit of the mechanic menu (spec 4.1): built when the menu opens, shown while the menu is
/// the top state with focus, rebuilt when something marks it out of date, destroyed when the menu closes.
/// </summary>
internal sealed class CardController(CardSource source, ConfigEntry<bool> enabled, ManualLogSource log, WarnOnce warnings)
{
    private const double TopStateRetrySeconds = 1;

    private StateMerchantMenu? menu;
    private bool contextSeen;
    private bool focused;
    private bool wasTop;
    private double topCheckBlockedUntil;
    private UIMerchantButtonSelector? highlighted;
    private CardView? view;
    private CardModel? model;
    private bool dirty;
    private double? retryAt;
    private bool failedThisVisit;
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

    public void Highlighted(StateMerchantMenu changed, UIMerchantButtonSelector button)
    {
        if (IsTracked(changed))
        {
            highlighted = button;
            dirty = true;
        }
    }

    public void Unhighlighted(StateMerchantMenu changed, UIMerchantButtonSelector button)
    {
        if (IsTracked(changed) && highlighted is not null && highlighted.Pointer == button.Pointer)
        {
            highlighted = null;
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
        bool top = IsTop(nowSeconds);
        if (top && !wasTop)
        {
            focused = true;
            dirty = true;
        }

        wasTop = top;
        bool wanted = enabled.Value && top && focused && !failedThisVisit;
        if (wanted && (dirty || retryAt <= nowSeconds))
        {
            Rebuild(context, nowSeconds);
        }

        view?.SetVisible(wanted && model is not null);
    }

    /// <summary>Destroys the card and forgets the visit: the menu closed, or the mod turned itself off.</summary>
    public void Close()
    {
        view?.Destroy();
        view = null;
        model = null;
        menu = null;
        highlighted = null;
        contextSeen = wasTop = dirty = failedThisVisit = false;
        retryAt = null;
        lastShown = "";
    }

    private void Rebuild(ContextUIMerchantMenu context, double nowSeconds)
    {
        dirty = false;
        retryAt = null;
        CardBuild build;
        try
        {
            build = source.Build(menu!, highlighted);
            model = build.Model;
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
            view ??= CardView.Create(context, log, warnings);
            view.Show(model);
        }
        catch (Exception exception)
        {
            Fail($"The stats card could not be created ({exception.GetType().Name}: {exception.Message}); it stays off until the menu is reopened\n{exception.StackTrace}");
            return;
        }

        Report($"Card shows {model.CarName} ({build.Description}): PI {model.PerformanceIndex} {model.ClassLetter}, bars "
            + $"{string.Join("/", Array.ConvertAll([.. model.Bars], bar => bar.Value))}"
            + (model.DamagePercent is { } damage ? $", damage {damage}%" : ""));
    }

    private void Fail(string warning)
    {
        failedThisVisit = true;
        model = null;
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
