using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// The close-up of one part of him: photos of what he could wear there, and paint for its color. Pointing at one puts it on, picking it keeps it.
/// What he doesn't own has a price, and picking it asks before it buys.
/// </summary>
public class CustomizePart : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerLookConfig config;
    [SerializeField] private PixelBodyData skin;
    [SerializeField] private MenuPage page;
    [SerializeField] private HandWriting[] tabs;
    [SerializeField] private PrisonerPhoto[] photos;
    [SerializeField] private PaintSmudge[] smudges;

    private const int NoPhoto = -1;
    private const float OpenStrength = 1f; // The menu you're in
    private const float OtherStrength = 0.5f;
    private const float LeastShown = 0.5f; // Of what a menu can change. With less than that, something is in the way
    private static readonly LookSlot[] Headgear = { LookSlot.Hair_Accessory, LookSlot.Face_Accessory }; // What can be in the way, the outside first

    public event System.Action<PrisonerLook, PrisonerLook, ShownClothes> OnTried; // All of it, what he really wears of that for now, and which clothes
    public event System.Action<PrisonerLook> OnKept;

    private readonly List<Color32> choices = new();
    private readonly List<LookSlot> takenOff = new(); // While you're in this menu
    private readonly Dictionary<LookSlot, int> mostChanges = new(); // Pixels, with nothing in the way
    private PrisonerPortrait portrait;
    private InputAction scrollAction;
    private CustomizeZoneData zone;
    private PrisonerLook look;
    private int tab;
    private int firstPhoto;
    private int asking = NoPhoto; // Whether you really want to buy this one

    void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int number = i;
            tabs[i].OnPressed += () => ShowTab(number);
        }

        for (int i = 0; i < photos.Length; i++)
        {
            int number = i;
            photos[i].OnPressed += () => HandlePhoto(number);
        }

        foreach (PaintSmudge smudge in smudges) smudge.OnPressed += Keep;
        page.OnChosen += HandleChosen;
    }

    void OnEnable()
    {
        scrollAction = InputManager.Get("Menu/ScrollWheel");
        CigaretteManager.OnChanged += ShowAll;
    }

    void OnDisable() { CigaretteManager.OnChanged -= ShowAll; }

    void Update()
    {
        float scroll = scrollAction.ReadValue<Vector2>().y;
        if (scroll != 0f) ShowMore(scroll < 0f ? 1 : -1);
    }

    public void Open(CustomizeZoneData newZone, PrisonerLook newLook)
    {
        portrait ??= new PrisonerPortrait(config, skin);
        zone = newZone;
        look = newLook;
        tab = 0;
        firstPhoto = 0;
        asking = NoPhoto;
        for (int i = 0; i < tabs.Length; i++)
        {
            bool isUsed = i < zone.tabs.Length;
            tabs[i].SetEnabled(isUsed);
            tabs[i].SetText(isUsed ? zone.tabs[i].label : "");
        }

        TakeOffHeadgear();
        FindWornPage();
        ShowAll();
        gameObject.SetActive(true);
        page.Choose(photos[GetWorn() - GetFirst() - firstPhoto]);
    }

    #region SHOWING
    private LookSlot GetSlot() { return zone.tabs[tab].slot; }
    private int GetFirst() { return PrisonerLook.IsRequired(GetSlot()) ? 1 : 0; } // Where the numbers start: 0 is nothing
    private int GetWorn() { return Mathf.Max(GetFirst(), look.parts[(int)GetSlot()]); }
    private int CountPhotos() { return config.parts.Count(GetSlot()) + 1 - GetFirst(); }

    private void ShowTab(int number)
    {
        tab = number;
        asking = NoPhoto;
        TakeOffHeadgear();
        FindWornPage();
        ShowAll();
        Try(look);
    }

    // When they don't all fit, there's a card after the last photo of each page for the next ones
    private int GetPageSize() { return CountPhotos() > photos.Length ? photos.Length - 1 : photos.Length; }
    private int CountPages() { return Mathf.CeilToInt(CountPhotos() / (float)GetPageSize()); }
    private int CountOnPage() { return Mathf.Min(GetPageSize(), CountPhotos() - firstPhoto); }
    private bool IsMore(int photo) { return CountPages() > 1 && photo == CountOnPage(); }
    private void FindWornPage() { firstPhoto = (GetWorn() - GetFirst()) / GetPageSize() * GetPageSize(); }

    private void ShowMore(int way)
    {
        int pages = CountPages();
        if (pages < 2) return;

        asking = NoPhoto;
        firstPhoto = (firstPhoto / GetPageSize() + way + pages) % pages * GetPageSize();
        ShowAll();
        if (!page.IsOnEnabled()) page.Choose(photos[0]);
        Try(GetTried(page.GetChosen())); // Another photo can be in the same place now
    }

    private void ShowAll()
    {
        for (int i = 0; i < zone.tabs.Length; i++) tabs[i].SetStrength(i == tab ? OpenStrength : OtherStrength);

        for (int i = 0; i < photos.Length; i++)
        {
            if (IsMore(i))
            {
                photos[i].ShowMore(firstPhoto / GetPageSize(), CountPages());
                continue;
            }

            int number = GetNumber(i);
            if (i >= CountOnPage())
            {
                photos[i].Hide();
                continue;
            }

            PrisonerLook tried = Copy(look);
            tried.parts[(int)GetSlot()] = (byte)number;
            portrait.Paint(tried, GetShown(tried), zone.tabs[tab].clothes, zone.tabs[tab].photoCorner, photos[i].GetPictureSize(), photos[i].GetPicture());
            photos[i].Show(number == GetWorn(), GetPriceState(i), ProfileManager.Instance.GetPrice(GetSlot(), number));
        }

        ShowColors();
    }

    // Some lists have the same color more than once, to make it more common in random prisoners
    private void ShowColors()
    {
        choices.Clear();
        foreach (Color color in config.GetChoices(zone.tabs[tab].color))
        {
            Color32 choice = color;
            if (!choices.Exists(other => IsSame(other, choice))) choices.Add(choice);
        }

        for (int i = 0; i < smudges.Length; i++)
        {
            if (i < choices.Count) smudges[i].Show(choices[i], IsSame(choices[i], look.colors[(int)zone.tabs[tab].color]));
            else smudges[i].Hide();
        }
    }

    private PriceState GetPriceState(int photo)
    {
        int number = GetNumber(photo);
        if (ProfileManager.Instance.Owns(GetSlot(), number)) return PriceState.Owned;
        if (ProfileManager.Instance.GetPrice(GetSlot(), number) > CigaretteManager.Instance.GetOwned()) return PriceState.Too_Expensive;
        return photo == asking ? PriceState.Asking : PriceState.Affordable;
    }

    private int GetNumber(int photo) { return firstPhoto + photo + GetFirst(); }
    private static bool IsSame(Color32 a, Color32 b) { return a.r == b.r && a.g == b.g && a.b == b.b; }
    #endregion

    #region TAKING OFF
    // A bucket hides his face, so it's only see-through while you change that
    private void TakeOffHeadgear()
    {
        takenOff.Clear();
        foreach (LookSlot slot in Headgear)
        {
            if (slot != GetSlot() && !IsVisible(zone.tabs[tab])) takenOff.Add(slot);
        }
    }

    private PrisonerLook GetShown(PrisonerLook from)
    {
        PrisonerLook shown = Copy(from);
        foreach (LookSlot slot in takenOff) shown.parts[(int)slot] = 0;
        return shown;
    }

    private bool IsVisible(CustomizeZoneData.Tab checkedTab)
    {
        if (!mostChanges.TryGetValue(checkedTab.slot, out int most))
        {
            PrisonerLook bare = Copy(look);
            foreach (LookSlot slot in Headgear) bare.parts[(int)slot] = 0;
            most = CountMostChanges(bare, checkedTab);
            mostChanges.Add(checkedTab.slot, most);
        }

        return CountMostChanges(GetShown(look), checkedTab) >= most * LeastShown;
    }

    // By the option you'd notice most
    private int CountMostChanges(PrisonerLook from, CustomizeZoneData.Tab checkedTab)
    {
        PrisonerLook tried = Copy(from);
        int first = PrisonerLook.IsRequired(checkedTab.slot) ? 1 : 0;
        int most = 0;
        for (int number = first; number <= config.parts.Count(checkedTab.slot); number++)
        {
            tried.parts[(int)checkedTab.slot] = (byte)number;
            if (number == first) portrait.Remember(tried, checkedTab.clothes);
            else most = Mathf.Max(most, portrait.CountChanges(tried, checkedTab.clothes));
        }

        return most;
    }
    #endregion

    #region PICKING
    private void HandlePhoto(int photo)
    {
        if (IsMore(photo))
        {
            ShowMore(1);
            page.Choose(photos[CountOnPage()]); // So you can go on pressing
            return;
        }

        switch (GetPriceState(photo))
        {
            case PriceState.Owned:
                Keep();
                break;
            case PriceState.Affordable:
                asking = photo;
                ShowAll();
                break;
            case PriceState.Asking:
                asking = NoPhoto;
                ProfileManager.Instance.BuyPiece(GetSlot(), GetNumber(photo));
                Keep();
                break;
        }
    }

    private void HandleChosen(MenuOption option)
    {
        if (asking != NoPhoto)
        {
            asking = NoPhoto;
            ShowAll();
        }

        Try(GetTried(option));
    }

    private void Try(PrisonerLook tried) { OnTried?.Invoke(tried, GetShown(tried), zone.tabs[tab].clothes); }

    private PrisonerLook GetTried(MenuOption option)
    {
        PrisonerLook tried = Copy(look);
        int photo = System.Array.IndexOf(photos, option);
        int smudge = System.Array.IndexOf(smudges, option);
        if (photo >= 0 && !IsMore(photo)) tried.parts[(int)GetSlot()] = (byte)GetNumber(photo);
        if (smudge >= 0) tried.colors[(int)zone.tabs[tab].color] = smudges[smudge].GetColor();
        return tried;
    }

    private void Keep()
    {
        look = GetTried(page.GetChosen());
        ShowAll();
        OnKept?.Invoke(look);
        Try(look);
    }

    private static PrisonerLook Copy(PrisonerLook from)
    {
        return new PrisonerLook { parts = (byte[])from.parts.Clone(), colors = (Color32[])from.colors.Clone() };
    }
    #endregion
}
