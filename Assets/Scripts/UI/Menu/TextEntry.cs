using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// A short word typed on the keyboard, letters and numbers only. Pasting works too.
/// </summary>
public class TextEntry
{
    private readonly int longest;

    public event System.Action OnChanged;
    public string Text { get; private set; } = "";

    public TextEntry(int newLongest) { longest = newLongest; }

    public void Start(string text)
    {
        Text = text;
        if (Keyboard.current != null) Keyboard.current.onTextInput += Type;
    }

    public void Stop()
    {
        if (Keyboard.current != null) Keyboard.current.onTextInput -= Type;
    }

    // What was typed stays on the wall until the next letter
    public void Restart() { Text = ""; }

    private void Paste()
    {
        foreach (char character in GUIUtility.systemCopyBuffer) Type(character);
    }

    private void Type(char character)
    {
        const char backspace = '\b';
        const char paste = '\u0016'; // What the keyboard sends for Ctrl+V

        if (character == paste)
        {
            Paste();
            return;
        }

        if (character == backspace && Text.Length > 0) Text = Text[..^1];
        else if (IsAllowed(character) && Text.Length < longest) Text += char.ToUpperInvariant(character);
        else return;

        OnChanged?.Invoke();
    }

    private static bool IsAllowed(char character) { return character < 128 && char.IsLetterOrDigit(character); }
}
