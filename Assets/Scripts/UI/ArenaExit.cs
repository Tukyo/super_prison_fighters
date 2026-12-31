using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The way back to the cells from a fight: pause, and once more to be sure. The fight goes on, so it never takes the controls away.
/// </summary>
public class ArenaExit : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject question;

    [Header("Settings")]
    [SerializeField] private float askTime = 2.5f; // Seconds to answer

    private InputAction pauseAction;
    private float asksUntil;

    void Start()
    {
        pauseAction = InputManager.Get("Global/Pause");
        question.SetActive(false);
    }

    void Update()
    {
        bool isAsking = Time.unscaledTime < asksUntil;
        if (question.activeSelf != isAsking) question.SetActive(isAsking);
        if (!pauseAction.WasPressedThisFrame() || !ConnectionManager.Instance.IsFromMenu()) return;

        if (isAsking) ConnectionManager.Instance.GoBackToCells();
        else asksUntil = Time.unscaledTime + askTime;
    }
}
