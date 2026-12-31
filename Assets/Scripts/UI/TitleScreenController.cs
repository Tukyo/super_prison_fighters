using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the title slam in, then asks for any button with a blinking line. A button before that skips to the end of it.
/// </summary>
public class TitleScreenController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TitleStamp stamp;
    [SerializeField] private GameObject prompt;
    [SerializeField] private MenuConfig config;

    private InputAction anyKeyAction;
    private float finishedAt = float.MaxValue;
    private bool isLeft; // Already on the way to the menu

    void OnEnable() { GameManager.OnApplicationStateChanged += HandleApplicationStateChanged; }

    void OnDisable()
    {
        GameManager.OnApplicationStateChanged -= HandleApplicationStateChanged;
        if (anyKeyAction != null) anyKeyAction.performed -= HandleAnyKey;
    }

    void Update()
    {
        if (!stamp.IsFinished || isLeft) return;

        finishedAt = Mathf.Min(finishedAt, Time.time);
        int blinks = Mathf.FloorToInt((Time.time - finishedAt) / config.promptBlinkTime);
        bool isShown = blinks % 2 == 0;
        if (prompt.activeSelf != isShown) prompt.SetActive(isShown);
    }

    private void HandleApplicationStateChanged(ApplicationState newState)
    {
        if (newState == ApplicationState.Menu) Leave();
        if (newState != ApplicationState.Title) return;

        anyKeyAction = InputManager.Get("Global/AnyKey");
        anyKeyAction.performed += HandleAnyKey;
        stamp.Play();
    }

    private void Leave()
    {
        isLeft = true;
        prompt.SetActive(false);
        if (anyKeyAction != null) anyKeyAction.performed -= HandleAnyKey;
    }

    private void HandleAnyKey(InputAction.CallbackContext context)
    {
        if (!stamp.IsFinished)
        {
            stamp.Skip();
            return;
        }

        GameManager.Instance.SetApplicationState(ApplicationState.Menu);
    }
}
