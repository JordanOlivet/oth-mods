using System;
using System.Collections.Generic;
using System.Globalization;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using OTH.CoDriver.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OTH.CoDriver.Game;

/// <summary>
/// What the <c>mouse</c> command plays: the pointer moved over an object, its left button pressed or not, as state events
/// queued in Unity's Input System (ADR-014). The player's own pointer does not move.
/// </summary>
internal static class MousePress
{
    public static IReadOnlyDictionary<string, object?> Press(UiPath path, double across, float button)
    {
        Mouse mouse = Mouse.current ?? throw new InvalidOperationException("the game has no mouse device");
        if (!mouse.enabled)
        {
            // The Input System drops a disabled device's events.
            throw new InvalidOperationException("the mouse is disabled in the game's input");
        }
        GameObject? target = UiDump.Find(path);
        if (target == null || !target.activeInHierarchy)
        {
            throw new InvalidOperationException($"no active object at {path.Text}");
        }
        Vector2 point = PointOn(target, (float)across);
        InputStateWriter.Queue(mouse, (mouse.position.x, point.x), (mouse.position.y, point.y), (mouse.leftButton, button));
        return new Dictionary<string, object?>
        {
            ["path"] = UiDump.HierarchyPath(target.transform),
            ["point"] = string.Create(CultureInfo.InvariantCulture, $"{point.x:0} {point.y:0}"),
        };
    }

    public static void Release()
    {
        Mouse mouse = Mouse.current ?? throw new InvalidOperationException("the game has no mouse device");
        InputStateWriter.Queue(mouse, (mouse.leftButton, 0f));
    }

    private static Vector2 PointOn(GameObject target, float across)
    {
        RectTransform? rect = target.transform.TryCast<RectTransform>();
        Canvas? canvas = target.GetComponentInParent<Canvas>();
        if (rect == null || canvas == null)
        {
            throw new InvalidOperationException($"{target.name} is not on a canvas");
        }
        Canvas root = canvas.rootCanvas;
        Camera? camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        var corners = new Il2CppStructArray<Vector3>(4);
        rect.GetWorldCorners(corners);
        Vector2 bottomLeft = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
        Vector2 topRight = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
        return new Vector2(Mathf.Lerp(bottomLeft.x, topRight.x, across), (bottomLeft.y + topRight.y) / 2);
    }
}
