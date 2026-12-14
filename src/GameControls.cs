using System;
using System.Collections.Generic;
using UnityEngine.InputSystem;

namespace FIHSync;

/// Switches the game's controls off while Mod sharing is open in game, so the mouse only moves the cursor (not the camera)
/// and clicks don't flip the phone (Body Accessories' GameControls). Controls come back once Enter, Esc, the left
/// mouse button and the panel key are let go, so the closing press never leaks into the game.
internal static class GameControls
{
    static readonly List<InputAction> paused = new();
    static bool waitingForRelease;

    public static bool Active { get; private set; }

    public static void Pause()
    {
        if (Active && !waitingForRelease) return;
        waitingForRelease = false;
        Active = true;
        try
        {
            var enabled = new Il2CppSystem.Collections.Generic.List<InputAction>();
            InputSystem.ListEnabledActions(enabled);
            for (var i = 0; i < enabled.Count; i++)
            {
                var action = enabled[i];
                if (action == null || IsPointer(action)) continue;
                action.Disable();
                paused.Add(action);
            }
        }
        catch (Exception e)
        {
            Plugin.Logger.LogWarning($"Couldn't pause the game's controls: {e.Message}");
        }
    }

    public static void Resume()
    {
        if (Active) waitingForRelease = true;
    }

    /// Gives the game its controls back right away (the mod is being switched off).
    public static void ReleaseNow()
    {
        foreach (var action in paused)
        {
            try { action?.Enable(); } catch { /* the action's owner may be gone */ }
        }
        paused.Clear();
        waitingForRelease = false;
        Active = false;
    }

    public static void Tick(Keyboard keyboard, Mouse mouse)
    {
        if (!waitingForRelease) return;
        if (keyboard != null && (keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed || keyboard.escapeKey.isPressed
                                 || keyboard[Plugin.PanelKey.Value].isPressed)) return;
        if (mouse != null && mouse.leftButton.isPressed) return;
        foreach (var action in paused)
        {
            try { action?.Enable(); } catch { /* the action's owner may be gone */ }
        }
        paused.Clear();
        waitingForRelease = false;
        Active = false;
    }

    /// The UI's pointing, clicking and scrolling stay on; everything else pauses.
    static bool IsPointer(InputAction action)
    {
        var map = action.actionMap;
        if (map != null && map.name != "UI") return false;
        var name = (action.name ?? "").ToLowerInvariant();
        return name.Contains("point") || name.Contains("click") || name.Contains("scroll") || name.Contains("tracked");
    }
}
