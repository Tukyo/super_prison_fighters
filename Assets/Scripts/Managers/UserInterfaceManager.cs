using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The screens that take the controls away from the player. Each has an action map with the same name in InputSystem_Actions.
/// </summary>
public enum UserInterfaceLayer
{
    Menu, // Your cell, customizing and the lobby
    Cards // Choosing one after a lost round
}

/// <summary>
/// Owns the stack of open screens. The last one opened is on top, and only its action map is on.
/// </summary>
public class UserInterfaceManager : MonoBehaviour
{
    public static UserInterfaceManager Instance { get; private set; }

    private readonly List<UserInterfaceLayer> openLayers = new();

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Also moves it up when it was already open further down
    public void OpenLayer(UserInterfaceLayer layer)
    {
        openLayers.Remove(layer);
        openLayers.Add(layer);
        ShowTop();
    }

    public void CloseLayer(UserInterfaceLayer layer)
    {
        openLayers.Remove(layer);
        ShowTop();
    }

    private void ShowTop()
    {
        if (InputManager.Instance == null) return; // The game is closing

        InputManager.Instance.SetTopLayer(openLayers.Count > 0 ? openLayers[^1] : null);
    }
}
