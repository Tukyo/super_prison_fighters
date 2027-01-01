using UnityEngine;

/// <summary>
/// Something in the world you can pick. Its position is its bottom left corner.
/// </summary>
public abstract class MenuOption : MonoBehaviour
{
    [SerializeField] private bool isEnabled = true;

    private const int Margin = 3; // Pixels around it that still count

    public event System.Action OnPressed;
    public event System.Action<bool> OnSelected;

    protected bool isSelected;

    public abstract Vector2Int GetSize(); // Pixels
    protected abstract void ShowSelected();
    protected abstract void ShowPressed();
    public virtual void SoundSelected() { } // Only when someone moves to it, not when its page opens on it

    public bool IsEnabled() { return isEnabled; }

    public void SetEnabled(bool newIsEnabled) { isEnabled = newIsEnabled; }

    public void SetSelected(bool newIsSelected)
    {
        if (newIsSelected == isSelected) return;

        isSelected = newIsSelected;
        ShowSelected();
        OnSelected?.Invoke(isSelected);
    }

    public void Press()
    {
        ShowPressed();
        OnPressed?.Invoke();
    }

    public Vector2 GetMiddle() { return (Vector2)transform.position + (Vector2)GetSize() * (0.5f * PixelScale.UnitsPerPixel); }

    public virtual bool Contains(Vector2 point)
    {
        Vector2 pixel = (point - (Vector2)transform.position) / PixelScale.UnitsPerPixel;
        Vector2Int size = GetSize();
        return pixel.x >= -Margin && pixel.x < size.x + Margin && pixel.y >= -Margin && pixel.y < size.y + Margin;
    }
}
