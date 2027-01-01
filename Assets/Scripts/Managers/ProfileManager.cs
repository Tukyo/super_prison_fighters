using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Your own prisoner and name, the pieces you bought for him, and how your weapons are painted. Kept between games.
/// </summary>
public class ProfileManager : MonoBehaviour, IDataPersistence
{
    [Header("References")]
    [SerializeField] private PlayerLookConfig looks;

    public const int LongestName = 10; // What still fits beside him on the board in Customize

    public static ProfileManager Instance { get; private set; }

    private string playerName = "";
    private PrisonerLook look;
    private readonly HashSet<string> bought = new();
    private readonly uint[] weaponPaints = new uint[System.Enum.GetValues(typeof(WeaponID)).Length];

    public string GetPlayerName() { return playerName; }
    public PrisonerLook GetLook() { return look; }

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start() { DataPersistenceManager.Instance.RegisterDataPersistenceObject(this); }

    void OnDestroy()
    {
        if (Instance != this) return;

        Instance = null;
        if (DataPersistenceManager.Instance != null) DataPersistenceManager.Instance.UnregisterDataPersistenceObject(this);
    }

    public void Change(PrisonerLook newLook, string newName)
    {
        look = newLook;
        playerName = newName;
        DataPersistenceManager.Instance.SaveGame();
    }

    #region WARDROBE
    // 0 is wearing nothing there
    public int GetPrice(LookSlot slot, int number) { return number == 0 ? 0 : looks.parts.Get(GetSharedSlot(slot), number).price; }
    public bool Owns(LookSlot slot, int number) { return GetPrice(slot, number) == 0 || bought.Contains(GetKey(slot, number)); }

    public void BuyPiece(LookSlot slot, int number) { Buy(GetKey(slot, number), GetPrice(slot, number)); }

    // For anything that isn't a piece of clothing
    public bool IsBought(string key) { return bought.Contains(key); }

    public void Buy(string key, int price)
    {
        bought.Add(key);
        CigaretteManager.Instance.Add(-price); // Saves both
    }

    public void LoseEverythingBought()
    {
        bought.Clear();
        System.Array.Clear(weaponPaints, 0, weaponPaints.Length);
        TakeOffUnowned();
        DataPersistenceManager.Instance.SaveGame();
    }

    // Both legs have the same pieces
    private static LookSlot GetSharedSlot(LookSlot slot)
    {
        if (slot == LookSlot.Back_Leg) return LookSlot.Front_Leg;
        return slot == LookSlot.Back_Leg_Accessory ? LookSlot.Front_Leg_Accessory : slot;
    }

    private static string GetKey(LookSlot slot, int number) { return GetSharedSlot(slot) + "_" + number; }

    // He goes back to what everyone starts with there
    private void TakeOffUnowned()
    {
        look.parts = (byte[])look.parts.Clone();
        for (int i = 0; i < PrisonerLook.SlotCount; i++)
        {
            if (!Owns((LookSlot)i, look.parts[i])) look.parts[i] = looks.firstLook.parts[i];
        }
    }
    #endregion

    #region WEAPONS
    public uint GetWeaponPaint(WeaponID id) { return weaponPaints[(int)id]; }
    public uint[] ListWeaponPaints() { return (uint[])weaponPaints.Clone(); }

    public void PaintWeapon(WeaponID id, uint paint)
    {
        weaponPaints[(int)id] = paint;
        DataPersistenceManager.Instance.SaveGame();
    }
    #endregion

    #region PERSISTENCE
    // The first time ever, you get the same plain prisoner as everyone
    public void LoadData(GameData data)
    {
        ProfileData saved = data.profileData;
        bool isUsable = saved.parts != null && saved.parts.Length == PrisonerLook.SlotCount && saved.colors != null && saved.colors.Length == PrisonerLook.ColorCount;
        look = isUsable ? new PrisonerLook { parts = saved.parts, colors = saved.colors } : looks.firstLook;
        playerName = saved.name;
        bought.Clear();
        bought.UnionWith(saved.bought);
        TakeOffUnowned();

        System.Array.Clear(weaponPaints, 0, weaponPaints.Length);
        foreach (WeaponPaintData painted in saved.weaponPaints)
        {
            if (System.Enum.TryParse(painted.weapon, out WeaponID id)) weaponPaints[(int)id] = painted.paint;
        }
    }

    public void SaveData(GameData data)
    {
        data.profileData.name = playerName;
        data.profileData.parts = look.parts;
        data.profileData.colors = look.colors;
        data.profileData.bought = new List<string>(bought);
        data.profileData.weaponPaints.Clear();
        for (int i = 0; i < weaponPaints.Length; i++)
        {
            if (weaponPaints[i] != 0) data.profileData.weaponPaints.Add(new WeaponPaintData { weapon = ((WeaponID)i).ToString(), paint = weaponPaints[i] });
        }
    }
    #endregion
}
