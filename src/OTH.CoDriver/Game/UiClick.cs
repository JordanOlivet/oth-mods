using System;
using System.Collections.Generic;
using OTH.CoDriver.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OTH.CoDriver.Game;

/// <summary>
/// What the <c>click</c> command plays: a click on one object through Unity's event system, as a mouse click
/// or a gamepad's submit would reach it, never through the operating system's input (ADR-013).
/// </summary>
internal static class UiClick
{
    public static IReadOnlyDictionary<string, object?> On(UiPath path)
    {
        string objectName = path.Text;
        GameObject target = UiDump.Find(path) ?? throw new InvalidOperationException($"no object at {objectName}");
        if (!target.activeInHierarchy)
        {
            throw new InvalidOperationException($"{objectName} is not active");
        }
        Selectable? selectable = target.GetComponent<Selectable>();
        if (selectable != null && !selectable.IsInteractable())
        {
            throw new InvalidOperationException($"{objectName} is not interactable");
        }
        EventSystem system = EventSystem.current ?? throw new InvalidOperationException("no event system in the scene");
        var pointer = new PointerEventData(system) { button = PointerEventData.InputButton.Left, clickCount = 1 };
        if (ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerClickHandler))
        {
            return Fields(target, "pointerClick");
        }
        if (ExecuteEvents.Execute(target, new BaseEventData(system), ExecuteEvents.submitHandler))
        {
            return Fields(target, "submit");
        }
        throw new InvalidOperationException($"{objectName} takes neither a pointer click nor a submit");
    }

    private static Dictionary<string, object?> Fields(GameObject target, string handler) => new()
    {
        ["path"] = UiDump.HierarchyPath(target.transform),
        ["handler"] = handler,
    };
}
