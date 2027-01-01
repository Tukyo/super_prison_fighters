using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Moves between a few options with the mouse, the keyboard or a gamepad. Works while its object is on.
/// </summary>
public class MenuPage : MonoBehaviour
{
    [SerializeField] private MenuOption[] options; // Starts at the first one you can pick
    [SerializeField] private bool isMouseOnly; // When the keys are for something else, like typing

    private const float FirstRepeat = 0.4f; // Seconds until holding a direction goes on
    private const float NextRepeat = 0.12f;

    public event System.Action OnCancelled;
    public event System.Action<MenuOption> OnChosen; // Moved to another one, not pressed

    private InputAction navigateAction;
    private InputAction submitAction;
    private InputAction cancelAction;
    private InputAction pointAction;
    private InputAction clickAction;
    private int selected;
    private Vector2Int heldDirection;
    private float repeatsAt;
    private int openedFrame;
    private Vector2 lastPoint;

    void OnEnable()
    {
        navigateAction = InputManager.Get("Menu/Navigate");
        submitAction = InputManager.Get("Menu/Submit");
        cancelAction = InputManager.Get("Menu/Cancel");
        pointAction = InputManager.Get("Menu/Point");
        clickAction = InputManager.Get("Menu/Click");
        openedFrame = Time.frameCount;
        lastPoint = pointAction.ReadValue<Vector2>();
        selected = -1;
        Select(isMouseOnly ? -1 : FindFirst());
    }

    void OnDisable()
    {
        foreach (MenuOption option in options) option.SetSelected(false);
    }

    void Update()
    {
        if (Time.frameCount == openedFrame) return; // What opened it doesn't press something in it too

        ReadPointer();
        if (!isMouseOnly) ReadDirection();
        if (!isMouseOnly && submitAction.WasPressedThisFrame()) PressSelected();
        else if (cancelAction.WasPressedThisFrame()) OnCancelled?.Invoke();
    }

    private void ReadPointer()
    {
        Vector2 point = pointAction.ReadValue<Vector2>();
        bool isClicked = clickAction.WasPressedThisFrame();
        if (point == lastPoint && !isClicked) return;

        lastPoint = point;
        Vector2 place = CameraManager.Instance.GetCameraController().GetWorldPoint(point);
        for (int i = 0; i < options.Length; i++)
        {
            if (!options[i].IsEnabled() || !options[i].Contains(place)) continue;

            Select(i);
            if (isClicked) PressSelected();
            return;
        }

        if (isMouseOnly) Select(-1);
    }

    private void ReadDirection()
    {
        Vector2 way = navigateAction.ReadValue<Vector2>();
        bool isSideways = Mathf.Abs(way.x) > Mathf.Abs(way.y);
        Vector2Int direction = Vector2Int.zero;
        if (isSideways && Mathf.Abs(way.x) > 0.5f) direction.x = (int)Mathf.Sign(way.x);
        if (!isSideways && Mathf.Abs(way.y) > 0.5f) direction.y = (int)Mathf.Sign(way.y);

        bool isNew = direction != heldDirection;
        heldDirection = direction;
        if (direction == Vector2Int.zero || !isNew && Time.unscaledTime < repeatsAt) return;

        repeatsAt = Time.unscaledTime + (isNew ? FirstRepeat : NextRepeat);
        Select(FindNext(direction));
    }

    private int FindFirst()
    {
        for (int i = 0; i < options.Length; i++)
        {
            if (options[i].IsEnabled()) return i;
        }

        return 0;
    }

    // The closest one that way, wherever it is on screen. Past the last one it goes around to the other side
    private int FindNext(Vector2Int direction)
    {
        const float asideCost = 2f; // One that's straight ahead is better than one that's off to the side
        const float leastAhead = 0.1f; // Units

        int next = selected;
        int farthestBack = selected;
        float best = float.MaxValue;
        float bestBack = -leastAhead;
        for (int i = 0; i < options.Length; i++)
        {
            if (i == selected || !options[i].IsEnabled()) continue;

            Vector2 way = options[i].GetMiddle() - options[selected].GetMiddle();
            float ahead = Vector2.Dot(way, direction);
            float aside = Mathf.Abs(Vector2.Dot(way, new Vector2(direction.y, direction.x)));
            if (ahead > leastAhead && ahead + aside * asideCost < best)
            {
                best = ahead + aside * asideCost;
                next = i;
            }

            if (ahead >= bestBack) continue;

            bestBack = ahead;
            farthestBack = i;
        }

        return best < float.MaxValue ? next : farthestBack;
    }

    public MenuOption GetChosen() { return options[selected]; }
    public bool IsOnEnabled() { return selected >= 0 && options[selected].IsEnabled(); }
    public void Choose(MenuOption option) { Select(System.Array.IndexOf(options, option)); }

    private void Select(int index)
    {
        bool isNew = index != selected;
        selected = index;
        for (int i = 0; i < options.Length; i++) options[i].SetSelected(i == selected && options[i].IsEnabled());
        if (!isNew || selected < 0) return;

        if (Time.frameCount != openedFrame) options[selected].SoundSelected();
        OnChosen?.Invoke(options[selected]);
    }

    private void PressSelected()
    {
        if (selected >= 0 && options[selected].IsEnabled()) options[selected].Press();
    }
}
