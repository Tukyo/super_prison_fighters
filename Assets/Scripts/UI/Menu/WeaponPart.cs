using System;
using UnityEngine;

/// <summary>
/// The close-up of one weapon: a tab for each part, and photos of every paint it can have. Pointing at one tries it, picking it keeps it.
/// What isn't bought yet has a price, and picking it asks before it buys.
/// </summary>
public class WeaponPart : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MenuPage page;
    [SerializeField] private HandWriting[] tabs;
    [SerializeField] private PrisonerPhoto[] photos;
    [SerializeField] private WeaponStand stand;

    private const int NoPhoto = -1;
    private const int StandWidth = 28; // Pixels
    private const float OpenStrength = 1f; // The part you're at
    private const float OtherStrength = 0.5f;

    private WeaponID id;
    private ItemLookData look;
    private uint paint;
    private int zone;
    private int asking = NoPhoto; // Whether you really want to buy this one

    void Awake()
    {
        for (int i = 0; i < tabs.Length; i++)
        {
            int number = i;
            tabs[i].OnPressed += () => ShowZone(number);
        }

        for (int i = 0; i < photos.Length; i++)
        {
            int number = i;
            photos[i].OnPressed += () => HandlePhoto(number);
        }

        page.OnChosen += HandleChosen;
    }

    void OnEnable() { CigaretteManager.OnChanged += ShowPhotos; }
    void OnDisable() { CigaretteManager.OnChanged -= ShowPhotos; }

    public void Open(WeaponID newId, ItemLookData newLook)
    {
        id = newId;
        look = newLook;
        paint = ProfileManager.Instance.GetWeaponPaint(id);
        for (int i = 0; i < tabs.Length; i++)
        {
            bool isUsed = i < look.zones.Length;
            tabs[i].SetEnabled(isUsed);
            tabs[i].SetText(isUsed ? look.zones[i].label : "");
        }

        ShowZone(0);
        gameObject.SetActive(true);
        page.Choose(photos[WeaponPaint.Get(paint, zone)]);
    }

    #region SHOWING
    private void ShowZone(int number)
    {
        zone = number;
        asking = NoPhoto;
        for (int i = 0; i < look.zones.Length; i++) tabs[i].SetStrength(i == zone ? OpenStrength : OtherStrength);
        ShowPhotos();
        stand.Show(look, paint, StandWidth);
    }

    // The first one is plain, and then one for each paint
    private void ShowPhotos()
    {
        for (int i = 0; i < photos.Length; i++)
        {
            if (i > look.zones[zone].paints.Length)
            {
                photos[i].Hide();
                continue;
            }

            look.PaintPicture(WeaponPaint.Set(paint, zone, i), zone, photos[i].GetPicture(), photos[i].GetPictureSize(), PrisonerPhoto.Background);
            photos[i].Show(i == WeaponPaint.Get(paint, zone), GetPriceState(i), GetPrice(i));
        }
    }

    private int GetPrice(int photo) { return photo == 0 ? 0 : look.zones[zone].paints[photo - 1].price; }
    private string GetKey(int photo) { return id + "_" + look.zones[zone].label + "_" + look.zones[zone].paints[photo - 1].label; }

    private PriceState GetPriceState(int photo)
    {
        if (photo == 0 || ProfileManager.Instance.IsBought(GetKey(photo))) return PriceState.Owned;
        if (GetPrice(photo) > CigaretteManager.Instance.GetOwned()) return PriceState.Too_Expensive;
        return photo == asking ? PriceState.Asking : PriceState.Affordable;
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

        int photo = Array.IndexOf(photos, option);
        stand.Show(look, photo < 0 ? paint : WeaponPaint.Set(paint, zone, photo), StandWidth);
    }

    private void HandlePhoto(int photo)
    {
        switch (GetPriceState(photo))
        {
            case PriceState.Owned:
                Keep(photo);
                break;
            case PriceState.Affordable:
                asking = photo;
                ShowPhotos();
                break;
            case PriceState.Asking:
                asking = NoPhoto;
                ProfileManager.Instance.Buy(GetKey(photo), GetPrice(photo));
                Keep(photo);
                break;
        }
    }

    private void Keep(int photo)
    {
        paint = WeaponPaint.Set(paint, zone, photo);
        ProfileManager.Instance.PaintWeapon(id, paint);
        ShowPhotos();
        stand.Show(look, paint, StandWidth);
    }
    #endregion
}
