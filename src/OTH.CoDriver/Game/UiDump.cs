using System;
using System.Collections.Generic;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using OTH.CoDriver.Core;
using TMPro;
using UnityEngine;

namespace OTH.CoDriver.Game;

/// <summary>
/// What the <c>ui</c> command reads of one object of the loaded scenes, found by name, inactive ones included:
/// whether it is active, its rectangle on the screen and its texts.
/// </summary>
internal static class UiDump
{
    public static IReadOnlyDictionary<string, object?> Of(UiPath path)
    {
        GameObject? found = Find(path);
        if (found == null)
        {
            return new Dictionary<string, object?> { ["exists"] = false };
        }
        return new Dictionary<string, object?>
        {
            ["exists"] = true,
            ["active"] = found.activeInHierarchy,
            ["rect"] = ScreenRect(found),
            ["path"] = HierarchyPath(found.transform),
            ["components"] = Components(found),
            ["children"] = Children(found),
            ["text"] = found.GetComponent<TMP_Text>()?.text,
            ["texts"] = Texts(found),
        };
    }

    /// <summary>The object at that path: its root found by name, then each step down its children.</summary>
    public static GameObject? Find(UiPath path)
    {
        GameObject? current = FindByName(path.Root);
        foreach (UiPathStep step in path.Steps)
        {
            if (current == null)
            {
                return null;
            }
            current = step.Name == null ? ChildAt(current.transform, step.Index) : ChildNamed(current.transform, step.Name);
        }
        return current;
    }

    private static GameObject? ChildAt(Transform parent, int index) =>
        index < parent.childCount ? parent.GetChild(index).gameObject : null;

    // The first active child of that name, else the first inactive one.
    private static GameObject? ChildNamed(Transform parent, string name)
    {
        GameObject? inactive = null;
        for (int index = 0; index < parent.childCount; index++)
        {
            GameObject child = parent.GetChild(index).gameObject;
            if (child.name != name)
            {
                continue;
            }
            if (child.activeInHierarchy)
            {
                return child;
            }
            inactive ??= child;
        }
        return inactive;
    }

    // The object of that name in a loaded scene, an active one first: FindObjectsOfTypeAll also returns
    // prefabs and assets, which belong to no scene.
    private static GameObject? FindByName(string objectName)
    {
        GameObject? inactive = null;
        foreach (UnityEngine.Object candidate in Resources.FindObjectsOfTypeAll(Il2CppType.Of<GameObject>()))
        {
            if (candidate.name != objectName)
            {
                continue;
            }
            GameObject? gameObject = candidate.TryCast<GameObject>();
            if (gameObject == null || !gameObject.scene.IsValid())
            {
                continue;
            }
            if (gameObject.activeInHierarchy)
            {
                return gameObject;
            }
            inactive ??= gameObject;
        }
        return inactive;
    }

    // The rectangle in screen pixels, from the top left corner as in a capture; null for an object off any canvas.
    private static Dictionary<string, object?>? ScreenRect(GameObject gameObject)
    {
        RectTransform? rect = gameObject.transform.TryCast<RectTransform>();
        Canvas? canvas = gameObject.GetComponentInParent<Canvas>(true);
        if (rect == null || canvas == null)
        {
            return null;
        }
        Canvas root = canvas.rootCanvas;
        Camera? camera = root.renderMode == RenderMode.ScreenSpaceOverlay ? null : root.worldCamera;
        var corners = new Il2CppStructArray<Vector3>(4);
        rect.GetWorldCorners(corners);
        float left = float.MaxValue, right = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
        foreach (Vector3 corner in corners)
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(camera, corner);
            left = Math.Min(left, point.x);
            right = Math.Max(right, point.x);
            bottom = Math.Min(bottom, point.y);
            top = Math.Max(top, point.y);
        }
        return new Dictionary<string, object?>
        {
            ["x"] = Math.Round(left, 1),
            ["y"] = Math.Round(Screen.height - top, 1),
            ["width"] = Math.Round(right - left, 1),
            ["height"] = Math.Round(top - bottom, 1),
        };
    }

    /// <summary>The object's path from its scene's root, as in Unity's hierarchy.</summary>
    public static string HierarchyPath(Transform transform) => PathFrom(null, transform);

    // The type names of the object's components, so a script sees what a click on it can reach.
    private static List<object?> Components(GameObject gameObject)
    {
        var names = new List<object?>();
        foreach (Component component in gameObject.GetComponents<Component>())
        {
            names.Add(component.GetIl2CppType().Name);
        }
        return names;
    }

    // The direct children's names, inactive ones marked, so a script walks down to an object without text.
    private static List<object?> Children(GameObject gameObject)
    {
        var children = new List<object?>();
        Transform parent = gameObject.transform;
        for (int index = 0; index < parent.childCount; index++)
        {
            GameObject child = parent.GetChild(index).gameObject;
            children.Add(child.activeSelf ? child.name : child.name + " (inactive)");
        }
        return children;
    }

    // Every active text under the object, with its path from it.
    private static List<object?> Texts(GameObject gameObject)
    {
        var texts = new List<object?>();
        foreach (TMP_Text text in gameObject.GetComponentsInChildren<TMP_Text>(false))
        {
            texts.Add(new Dictionary<string, object?>
            {
                ["path"] = PathFrom(gameObject.transform, text.transform),
                ["text"] = text.text,
            });
        }
        return texts;
    }

    private static string PathFrom(Transform? root, Transform transform)
    {
        var names = new List<string>();
        for (Transform? current = transform; current != null && current.Pointer != root?.Pointer; current = current.parent)
        {
            names.Add(current.name);
        }
        names.Reverse();
        return names.Count == 0 ? "." : string.Join('/', names);
    }
}
