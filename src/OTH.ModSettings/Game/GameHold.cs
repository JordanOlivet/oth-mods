using BepInEx.Logging;
using FunCore.Managers;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OTH.ModSettings.Game;

/// <summary>
/// What the panel takes from the game while it is open and gives back when it closes (ADR-019): the input map, the event
/// system's selection, and the closing of the menu under it.
/// </summary>
internal sealed class GameHold(ManualLogSource log)
{
    // The press that closed the panel must be over before the menu under it hears B or Escape again.
    private const float ReleaseSeconds = 0.3f;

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
        log.LogInfo($"Panel opened over {stateBelow ?? "no state"}");
    }

    public void GiveBack()
    {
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
