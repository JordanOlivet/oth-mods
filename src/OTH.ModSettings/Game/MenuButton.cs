using System;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace OTH.ModSettings.Game;

/// <summary>A button of ours in a menu of the game: a copy of one of the menu's own, so it has their look and their sounds.</summary>
internal static class MenuButton
{
    /// <summary>Copies <paramref name="model"/> and places the copy right after it, for the eye and for the pad.</summary>
    public static UIButtonSelector CopyAfter(UIButtonSelector model, string name, string text, Action onPressed)
    {
        UIButtonSelector button = UnityEngine.Object.Instantiate(model.gameObject, model.transform.parent).Cast<GameObject>().GetComponent<UIButtonSelector>();
        button.gameObject.name = name;
        button.transform.SetSiblingIndex(model.transform.GetSiblingIndex() + 1);
        FunTextTMP label = button.GetComponentInChildren<FunTextTMP>(true);
        // Its translation would write the copied button's text back. An empty one, never null: the label reads it when it
        // is disabled and destroyed.
        label.ClearTextChangeHandler();
        label.textLocalization = new LocalizedString();
        label.text = text;
        button.OnPointerClickOrSubmit = (Il2CppSystem.Action<UIButtonSelector>)(_ => onPressed());
        Link(model, button);
        return button;
    }

    // The menu's buttons may name their neighbours: the new one takes its place between the model and what followed it. In
    // the interop a Navigation is an object, not a value: each button's is read anew, or changing one would change the other.
    private static void Link(UIButtonSelector model, UIButtonSelector added)
    {
        Navigation own = model.navigation;
        if (own.mode != Navigation.Mode.Explicit)
        {
            return;
        }

        Selectable? next = own.selectOnDown;
        own.selectOnUp = model;
        added.navigation = own;
        Navigation before = model.navigation;
        before.selectOnDown = added;
        model.navigation = before;
        if (next != null)
        {
            Navigation after = next.navigation;
            after.selectOnUp = added;
            next.navigation = after;
        }
    }
}
