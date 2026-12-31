using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Owns the input actions. One map is on at a time: the top screen's, or the player's when no screen is open. Global always is.
/// </summary>
public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    private InputSystem_Actions actions;
    private Dictionary<string, InputAction> inputMap;
    private readonly Dictionary<UserInterfaceLayer, InputActionMap> layerMaps = new();
    private UserInterfaceLayer? topLayer; // Null when no screen is open
    private bool isSwitchPending;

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
            return;
        }

        actions = new InputSystem_Actions();

        CacheAllActions();
        CacheLayerMaps();

        actions.Global.Enable();
        SwitchMaps();
    }

    // At the end of the frame, so the press that opens or closes a screen never counts twice
    void LateUpdate()
    {
        if (!isSwitchPending) return;

        isSwitchPending = false;
        SwitchMaps();
    }

    void OnDestroy()
    {
        if (Instance != this) return;

        actions.Disable();
        actions.Dispose();
        Instance = null;
    }

    #region INPUT ACTIONS
    private void CacheAllActions()
    {
        inputMap = new Dictionary<string, InputAction>();

        foreach (InputAction action in actions.asset)
        {
            inputMap[$"{action.actionMap.name}/{action.name}"] = action;
        }
    }

    // Each layer's map has its name. A missing one throws right at the start
    private void CacheLayerMaps()
    {
        foreach (UserInterfaceLayer layer in System.Enum.GetValues(typeof(UserInterfaceLayer)))
        {
            layerMaps[layer] = actions.asset.FindActionMap(layer.ToString(), true);
        }
    }

    public static InputAction Get(string actionName)
    {
        if (Instance.inputMap.TryGetValue(actionName, out InputAction action)) return action;

        Debug.LogError($"Input action '{actionName}' not found.");
        return null;
    }
    #endregion

    #region MAPS
    // Only UserInterfaceManager calls this
    public void SetTopLayer(UserInterfaceLayer? layer)
    {
        topLayer = layer;
        isSwitchPending = true;
    }

    private void SwitchMaps()
    {
        foreach (KeyValuePair<UserInterfaceLayer, InputActionMap> layerMap in layerMaps)
        {
            if (layerMap.Key == topLayer) layerMap.Value.Enable();
            else layerMap.Value.Disable();
        }

        if (topLayer == null) actions.Player.Enable();
        else actions.Player.Disable();
    }
    #endregion
}
