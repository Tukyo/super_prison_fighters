using UnityEngine;

/// <summary>
/// Writes a friend's code on the wall while you type it. Joins by itself once it's complete.
/// </summary>
public class JoinPage : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private HandWriting code;
    [SerializeField] private HandWriting message;

    public event System.Action<string> OnEntered;

    private readonly TextEntry entry = new(SessionManager.CodeLength);
    private bool isJoining;
    private bool isCursorShown;

    private const string Hint = "Type it"; // Until the first letter
    private const string SmallHint = "OR PASTE IT";
    private const float HintStrength = 0.6f;
    private const float CursorTime = 0.45f; // Seconds it shows, then the same without it

    void OnEnable()
    {
        entry.OnChanged += HandleChanged;
        Reopen("");
        entry.Start("");
    }

    void OnDisable()
    {
        entry.OnChanged -= HandleChanged;
        entry.Stop();
    }

    // For another try, after something went wrong
    public void Reopen(string reason)
    {
        isJoining = false;
        entry.Restart();
        if (reason.Length > 0)
        {
            message.SetText(reason);
            return;
        }

        code.SetStrength(HintStrength);
        code.SetText(Hint);
        message.SetText(SmallHint);
    }

    void Update()
    {
        bool isShown = !isJoining && entry.Text.Length > 0 && Mathf.Repeat(Time.time, CursorTime * 2f) < CursorTime;
        if (isShown == isCursorShown) return;

        isCursorShown = isShown;
        if (entry.Text.Length > 0) code.SetText(entry.Text + (isShown ? "_" : ""));
    }

    private void HandleChanged()
    {
        if (isJoining) return;

        if (entry.Text.Length == 0)
        {
            Reopen("");
            return;
        }

        isCursorShown = false;
        code.SetStrength(1f);
        code.SetText(entry.Text);
        message.SetText("");
        if (entry.Text.Length < SessionManager.CodeLength) return;

        isJoining = true;
        message.SetText("JOINING...");
        OnEntered?.Invoke(entry.Text);
    }
}
