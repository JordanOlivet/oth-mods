using System;
using OTH.ModSettings.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OTH.ModSettings.Game;

/// <summary>The mouse on the open panel: it selects, clicks, slides a bar while held, and its wheel moves the selection.</summary>
internal sealed class PanelMouse
{
    private Vector2? last;
    private PanelHit? heldBar;

    /// <summary>The panel opened: a pointer resting on it does not change what the player left selected.</summary>
    public void Begin()
    {
        last = null;
        heldBar = null;
    }

    /// <summary>Plays this frame's mouse on the panel, one effect at a time.</summary>
    public void Poll(PanelState state, PanelView view, Action<PanelEffect> apply)
    {
        if (Mouse.current is not { } mouse)
        {
            return;
        }

        Vector2 position = mouse.position.ReadValue();
        bool moved = last is { } before && (position - before).sqrMagnitude > 0.5f;
        last = position;
        float scale = Screen.height / PanelGeometry.ScreenHeight;
        float x = position.x / scale;
        float y = (Screen.height - position.y) / scale;

        if (mouse.leftButton.wasPressedThisFrame)
        {
            if (view.HintAt(x, y) is { } action)
            {
                apply(state.Apply(action));
                return;
            }

            PanelHit hit = view.HitAt(x, y);
            apply(state.Click(hit));
            heldBar = state.HoldsBar(hit) ? hit : null;
        }
        else if (!mouse.leftButton.isPressed)
        {
            heldBar = null;
        }

        // The keyboard or the pad may have moved the selection to another bar meanwhile.
        bool sliding = heldBar is { } bar && state.HoldsBar(bar);
        if (moved)
        {
            apply(sliding ? state.Slide(PanelGeometry.FractionAt(x)) : state.Point(view.HitAt(x, y)));
        }

        float wheel = mouse.scroll.y.ReadValue();
        if (wheel != 0 && !sliding)
        {
            apply(state.Apply(wheel > 0 ? PanelAction.Up : PanelAction.Down));
            // The list may have scrolled under a pointer that did not move.
            if (view.HitAt(x, y) is { Zone: HitZone.Mod } under)
            {
                apply(state.Point(under));
            }
        }
    }
}
