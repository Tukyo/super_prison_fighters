using UnityEngine;

/// <summary>
/// A weapon standing in the menu, drawn the same way as in a fight. It stands in the middle of its place, and can be picked.
/// </summary>
public class WeaponStand : MenuOption
{
    [Header("References")]
    [SerializeField] private PixelBody pixelBody;
    [SerializeField] private PlayerLookConfig looks;

    private bool isReady;
    private Vector2Int size = Vector2Int.one;

    public override Vector2Int GetSize() { return size; }

    // The width is how much room it has, in pixels
    public void Show(ItemLookData look, uint paint, int width)
    {
        if (!isReady) pixelBody.Initialize(looks);

        isReady = true;
        RectInt drawn = look.GetShape().bounds;
        size = new Vector2Int(width, drawn.height);
        Vector2 place = look.GetShape().GetBalance() - drawn.position; // PixelBody draws it around that point
        pixelBody.transform.localPosition = (place + new Vector2((width - drawn.width) / 2, 0f)) * PixelScale.UnitsPerPixel;
        pixelBody.SetWeapon(look, look.GetDrawing(false, true, paint), paint);
        pixelBody.ShowWeaponAlone(1f);
        ShowSelected();
    }

    // A thin light line, like around a weapon he could pick up
    protected override void ShowSelected()
    {
        if (isReady) pixelBody.SetPickUpLook(isSelected ? 1f : 0f, 0f);
    }

    protected override void ShowPressed() { }
}
