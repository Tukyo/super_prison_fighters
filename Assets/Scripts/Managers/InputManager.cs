using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class InputManager : MonoBehaviour
{
    public static InputManager Instance { get; private set; }

    private InputSystem_Actions actions;
    private Dictionary<string, InputAction> inputMap;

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

        actions.Player.Enable();
        actions.UI.Enable();
    }

    void OnDestroy()
    {
        if (Instance != this) return;

        actions.Player.Disable();
        actions.UI.Disable();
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

    public static InputAction Get(string actionName)
    {
        if (Instance.inputMap.TryGetValue(actionName, out InputAction action)) return action;

        Debug.LogError($"Input action '{actionName}' not found.");
        return null;
    }
    #endregion
}
