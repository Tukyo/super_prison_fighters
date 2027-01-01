using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lets the title slam in, then asks for any button with a line that blinks to the beat. A button before that skips to the end of it.
/// </summary>
public class TitleScreenController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private TitleStamp stamp;
    [SerializeField] private GameObject prompt;

    private InputAction anyKeyAction;
    private int finishedBeat = -1; // Below 0 until the title is done
    private bool isBlinking; // From the next beat on
    private bool isShownOnEven;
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

        bool isShown = IsOnBeat();
        if (prompt.activeSelf != isShown) prompt.SetActive(isShown);
    }

    // One beat it shows, the next one it doesn't. Without music it always shows
    private bool IsOnBeat()
    {
        if (!AudioManager.Instance.TryGetBeat(SoundID.Main_Menu_Theme, out float exactBeat)) return true;

        int beat = Mathf.FloorToInt(exactBeat);
        if (finishedBeat < 0) finishedBeat = beat;
        if (!isBlinking && beat != finishedBeat)
        {
            isBlinking = true;
            isShownOnEven = beat % 2 == 0;
        }

        return isBlinking && beat % 2 == 0 == isShownOnEven;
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
