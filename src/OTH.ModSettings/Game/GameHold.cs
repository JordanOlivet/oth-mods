using System;
using System.Collections.Generic;
using BepInEx.Logging;
using FunCore.Managers;
using HarmonyLib;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace OTH.ModSettings.Game;

/// <summary>
/// What the panel takes from the game while it is open and gives back when it closes (ADR-019, ADR-024): the input
/// map and its actions, the event system's selection, and the closing of the menu under it.
/// </summary>
internal sealed class GameHold(ManualLogSource log)
{
    // The press that closed the panel must be over before the menu under it hears B or Escape again.
    private const float ReleaseSeconds = 0.3f;

    // The hold of the open panel, for the patch, which is static.
    private static GameHold? holding;

    private readonly List<InputAction> silenced = [];
    private Il2CppSystem.Guid map;
    private GameObject? selectedBefore;
    private StateUIPoppableState? held;
    private float releaseAt;
    private string? stateBelow;

    /// <summary>The maps the panel opens over: driving and the menus, not a loading screen, a cutscene or the photo mode.</summary>
    public static bool CanOpen =>
        GameInput.IsReady
        && (GameInput.IsMapActive(GameInput.Map.Driving)
            || GameInput.IsMapActive(GameInput.Map.UI)
            || GameInput.IsMapActive(GameInput.Map.UIWithCameraZoomAndOrbit)
            || GameInput.IsMapActive(GameInput.Map.UIWithCameraZoomOrbitAndMouse)
            || GameInput.IsMapActive(GameInput.Map.MapScreen))
        && !GameInput.IsMapActive(GameInput.Map.LoadingScreen);

    /// <summary>The game moved to another screen under the panel.</summary>
    public bool Moved => TopState()?.GetIl2CppType().Name != stateBelow;

    /// <summary>Hears the game turn its actions on, as it does when the input device changes.</summary>
    public static void Install(Harmony harmony) =>
        harmony.Patch(
            AccessTools.Method(typeof(GameInput), nameof(GameInput.ActivateMapActions)) ?? throw new MissingMethodException(nameof(GameInput), nameof(GameInput.ActivateMapActions)),
            postfix: new HarmonyMethod(typeof(GameHold), nameof(AfterActivation)));

    public void Take()
    {
        // Opened again within the release time: the menu below is still held from before.
        Release();
        EventSystem? events = EventSystem.current;
        selectedBefore = events == null ? null : events.currentSelectedGameObject;
        var top = TopState();
        stateBelow = top?.GetIl2CppType().Name;
        StateUIPoppableState? menu = top?.TryCast<StateUIPoppableState>();
        if (menu is not null && menu.CanPop)
        {
            menu.CanPop = false;
            held = menu;
        }

        map = GameInput.PushMap(GameInput.Map.UI);
        try
        {
            holding = this;
            Silence();
        }
        catch
        {
            // The panel is not open yet: nobody else would give the input back.
            GiveBack();
            throw;
        }

        log.LogInfo($"Panel opened over {stateBelow ?? "no state"}");
    }

    /// <summary>
    /// Turns off the game's own menu actions. The game turns them on again when the input device changes, during the very
    /// press that changes it, which would then act: hence the patch; the call at each frame covers any other way.
    /// A screen listens to them directly, whether or not a map was pushed over it: the panel's A started the drive from
    /// the lobby. The panel hears copies of them (<see cref="PanelInput"/>).
    /// </summary>
    public void Silence()
    {
        InputActionMap menu = GameInput.PlayerInputActions.m_UI;
        if (!menu.enabled)
        {
            return;
        }

        var actions = menu.actions;
        for (int index = 0; index < actions.Count; index++)
        {
            InputAction action = actions[index];
            if (action.enabled)
            {
                action.Disable();
                silenced.Add(action);
            }
        }
    }

    public void GiveBack()
    {
        holding = null;
        // Before the map goes: the game then turns off what the screen below does not use.
        foreach (InputAction action in silenced)
        {
            action.Enable();
        }

        silenced.Clear();
        GameInput.PopMap(map);
        releaseAt = Time.unscaledTime + ReleaseSeconds;
        EventSystem? events = EventSystem.current;
        if (events != null && selectedBefore != null)
        {
            events.SetSelectedGameObject(selectedBefore);
        }

        selectedBefore = null;
    }

    /// <summary>Each frame while the panel is closed.</summary>
    public void Tick()
    {
        if (held is not null && Time.unscaledTime >= releaseAt)
        {
            Release();
        }
    }

    private static void AfterActivation() => holding?.Silence();

    private void Release()
    {
        if (held is not null)
        {
            held.CanPop = true;
            held = null;
        }
    }

    private static FunCore.StateMachine.State? TopState()
    {
        GameStateManager? manager = HybridSingleton<GameStateManager>.Instance;
        // PeekState throws on an empty stack, as it is while the game starts.
        return manager?.gameStateMachine?.stateStack?.Count > 0 ? manager.PeekState() : null;
    }
}
