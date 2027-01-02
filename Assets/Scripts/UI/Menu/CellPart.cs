using System;
using UnityEngine;

/// <summary>
/// The close-up of one place in your cell: photos of what can go there, and then of every look it can have. Pointing at one puts it in the room,
/// picking it keeps it. What isn't bought yet has a price, and picking it asks before it buys.
/// </summary>
public class CellPart : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CellRegistry registry;
    [SerializeField] private CellFurniture furniture;
    [SerializeField] private MenuPage page;
    [SerializeField] private Transform photoGroup;
    [SerializeField] private PrisonerPhoto[] photos;

    [Header("Words")]
    [SerializeField] private Transform wordGroup;
    [SerializeField] private HandWriting[] title; // Two lines
    [SerializeField] private HandWriting nothing;
    [SerializeField] private HandWriting back;

    public event Action OnClosed;

    private const int NoPhoto = -1;
    private const int NoItem = 0;
    private const int LongestLine = 11; // Letters
    private const int RoomMiddle = 79; // Pixels from the left end of the floor. The photos go on the other side of what you change
    private const int LowPlace = 32; // Pixels above the floor. Below that, the words go to the top
    // Pixels from the middle of the world
    private static readonly Vector2Int PhotosLeft = new(-269, 88);
    private static readonly Vector2Int PhotosRight = new(-192, 88);
    private static readonly Vector2Int WordsLeft = new(-265, 0);
    private static readonly Vector2Int WordsRight = new(-184, 0);
    private const int WordsTop = 99;
    private const int WordsBottom = 51;

    private CellSlot slot;
    private CellSlotData data;
    private CellLook look;
    private int openItem; // Whose looks are on the photos, or none for the things themselves
    private int asking = NoPhoto; // Whether you really want to buy this one

    void Awake()
    {
        for (int i = 0; i < photos.Length; i++)
        {
            int number = i;
            photos[i].OnPressed += () => HandlePhoto(number);
        }

        nothing.OnPressed += HandleNothing;
        back.OnPressed += HandleBack;
        page.OnCancelled += HandleBack;
        page.OnChosen += HandleChosen;
    }

    void OnEnable() { CigaretteManager.OnChanged += ShowPhotos; }
    void OnDisable() { CigaretteManager.OnChanged -= ShowPhotos; }

    public void Open(CellSlot newSlot)
    {
        slot = newSlot;
        data = registry.Get(slot);
        look = ProfileManager.Instance.GetCell();
        openItem = NoItem;
        bool isOnTheRight = data.roomPlace.x >= RoomMiddle;
        Vector2Int words = isOnTheRight ? WordsRight : WordsLeft;
        words.y = data.roomPlace.y < LowPlace ? WordsTop : WordsBottom;
        photoGroup.position = (Vector2)(isOnTheRight ? PhotosLeft : PhotosRight) * PixelScale.UnitsPerPixel;
        wordGroup.position = (Vector2)words * PixelScale.UnitsPerPixel;
        gameObject.SetActive(true);
        ShowItems();
    }

    #region SHOWING
    private void ShowItems()
    {
        int last = openItem != NoItem ? openItem : look.items[(int)slot];
        openItem = NoItem;
        asking = NoPhoto;
        nothing.SetEnabled(!data.isRequired);
        nothing.SetText(data.isRequired ? "" : "NOTHING");
        ShowPhotos();
        Point(photos[Mathf.Max(0, last - 1)]);
    }

    private void ShowVariants(int item)
    {
        openItem = item;
        asking = NoPhoto;
        nothing.SetEnabled(false);
        nothing.SetText("");
        ShowPhotos();
        Point(photos[look.items[(int)slot] == item ? look.variants[(int)slot] : 0]);
    }

    // The page says nothing when it was there already
    private void Point(MenuOption option)
    {
        page.Choose(option);
        Try(option);
    }

    private int CountPhotos() { return openItem == NoItem ? data.items.Length : GetItem(openItem).variants.Length; }
    private CellItemData GetItem(int item) { return data.items[item - 1]; }
    private int GetItemOn(int photo) { return openItem == NoItem ? photo + 1 : openItem; }

    // A thing looks like yours on its photo, if it's the one you have
    private int GetVariantOn(int photo)
    {
        if (openItem != NoItem) return photo;
        return look.items[(int)slot] == photo + 1 ? look.variants[(int)slot] : 0;
    }

    private bool IsInCell(int photo) { return look.items[(int)slot] == GetItemOn(photo) && look.variants[(int)slot] == GetVariantOn(photo); }

    private void ShowPhotos()
    {
        for (int i = 0; i < photos.Length; i++)
        {
            if (i >= CountPhotos())
            {
                photos[i].Hide();
                continue;
            }

            Paint(GetItem(GetItemOn(i)).variants[GetVariantOn(i)].piece, photos[i]);
            photos[i].Show(IsInCell(i), GetPriceState(i), ProfileManager.Instance.GetCellPrice(slot, GetItemOn(i), GetVariantOn(i)));
        }
    }

    // In the middle, or the part of it that says the most
    private void Paint(ArenaPieceData piece, PrisonerPhoto photo)
    {
        Color32[] picture = photo.GetPicture();
        Vector2Int pictureSize = photo.GetPictureSize();
        Vector2Int spare = piece.size - pictureSize;
        Vector2Int corner = new(FindCorner(spare.x, data.photoPivot.x), FindCorner(spare.y, data.photoPivot.y));
        for (int i = 0; i < picture.Length; i++)
        {
            Vector2Int pixel = new Vector2Int(i % pictureSize.x, i / pictureSize.x) + corner;
            bool isInside = pixel.x >= 0 && pixel.y >= 0 && pixel.x < piece.size.x && pixel.y < piece.size.y;
            byte color = isInside ? piece.pixels[pixel.y * piece.size.x + pixel.x] : (byte)0;
            picture[i] = color == 0 ? PrisonerPhoto.Background : piece.colors[color - 1];
        }
    }

    private static int FindCorner(int spare, float pivot) { return Mathf.FloorToInt(spare * (spare > 0 ? pivot : 0.5f)); }

    private PriceState GetPriceState(int photo)
    {
        int item = GetItemOn(photo);
        int variant = GetVariantOn(photo);
        if (ProfileManager.Instance.OwnsCellThing(slot, item, variant)) return PriceState.Owned;
        if (ProfileManager.Instance.GetCellPrice(slot, item, variant) > CigaretteManager.Instance.GetOwned()) return PriceState.Too_Expensive;
        return photo == asking ? PriceState.Asking : PriceState.Affordable;
    }

    // Long names go on two lines
    private void ShowTitle(string text)
    {
        int space = text.Length > LongestLine ? text.IndexOf(' ') : -1;
        title[0].SetText(space < 0 ? text : text.Substring(0, space));
        title[1].SetText(space < 0 ? "" : text.Substring(space + 1));
    }
    #endregion

    #region PICKING
    private void HandleChosen(MenuOption option)
    {
        if (asking != NoPhoto)
        {
            asking = NoPhoto;
            ShowPhotos();
        }

        Try(option);
    }

    private void Try(MenuOption option)
    {
        CellLook tried = look.Copy();
        int photo = Array.IndexOf(photos, option);
        if (photo >= 0 && photo < CountPhotos())
        {
            tried.Set(slot, GetItemOn(photo), GetVariantOn(photo));
            ShowTitle(openItem == NoItem ? GetItem(photo + 1).label : GetItem(openItem).variants[photo].label);
        }
        else
        {
            if (option == nothing) tried.Set(slot, NoItem, 0);
            ShowTitle(openItem == NoItem ? data.label : GetItem(openItem).label);
        }

        furniture.Show(tried);
    }

    private void HandlePhoto(int photo)
    {
        if (openItem == NoItem)
        {
            ShowVariants(photo + 1);
            return;
        }

        switch (GetPriceState(photo))
        {
            case PriceState.Owned:
                Keep(openItem, photo);
                break;
            case PriceState.Affordable:
                asking = photo;
                ShowPhotos();
                break;
            case PriceState.Asking:
                asking = NoPhoto;
                ProfileManager.Instance.BuyCellThing(slot, openItem, photo);
                Keep(openItem, photo);
                break;
        }
    }

    private void HandleNothing() { Keep(NoItem, 0); }

    private void Keep(int item, int variant)
    {
        look = look.Copy();
        look.Set(slot, item, variant);
        ProfileManager.Instance.ChangeCell(look);
        ShowPhotos();
        furniture.Show(look);
    }

    private void HandleBack()
    {
        if (openItem == NoItem) OnClosed?.Invoke();
        else ShowItems();
    }
    #endregion
}
