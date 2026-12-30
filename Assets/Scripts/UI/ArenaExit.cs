using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The way back to the cells from a fight: cancel, and once more to be sure.
/// </summary>
public class ArenaExit : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private GameObject question;

    [Header("Settings")]
    [SerializeField] private float askTime = 2.5f; // Seconds to answer

    private InputAction cancelAction;
    private float asksUntil;

    void Start()
    {
        cancelAction = InputManager.Get("UI/Cancel");
        question.SetActive(false);
    }

    void Update()
    {
        bool isAsking = Time.unscaledTime < asksUntil;
        if (question.activeSelf != isAsking) question.SetActive(isAsking);
        if (!cancelAction.WasPressedThisFrame() || !ConnectionManager.Instance.IsFromMenu()) return;

        if (isAsking) ConnectionManager.Instance.GoBackToCells();
        else asksUntil = Time.unscaledTime + askTime;
    }
}
