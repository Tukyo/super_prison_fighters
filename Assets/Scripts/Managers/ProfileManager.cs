using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Your own prisoner and name, the pieces you bought for him, how your weapons are painted, and what's in your cell. Kept between games.
/// </summary>
public class ProfileManager : MonoBehaviour, IDataPersistence
{
    [Header("References")]
    [SerializeField] private PlayerLookConfig looks;
    [SerializeField] private CellRegistry cellSlots;

    public const int LongestName = 10; // What still fits beside him on the board in Customize

    public static ProfileManager Instance { get; private set; }

    private string playerName = "";
    private PrisonerLook look;
    private CellLook cell;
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
        cell = cellSlots.CreateFirstLook();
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

    #region CELL
    public CellLook GetCell() { return cell; }

    public void ChangeCell(CellLook newCell)
    {
        cell = newCell;
        DataPersistenceManager.Instance.SaveGame();
    }

    // Items count from 1, like in a CellLook
    public bool OwnsCellThing(CellSlot slot, int item, int variant)
    {
        bool isFree = GetCellVariant(slot, item, variant).price == 0;
        if (variant != 0 && isFree) return OwnsCellThing(slot, item, 0);
        return isFree || bought.Contains(GetCellKey(slot, item, variant));
    }

    // Another look also costs the thing itself, until you have that
    public int GetCellPrice(CellSlot slot, int item, int variant)
    {
        int price = GetCellVariant(slot, item, variant).price;
        bool isComplete = variant == 0 || OwnsCellThing(slot, item, 0);
        return isComplete ? price : price + GetCellVariant(slot, item, 0).price;
    }

    public void BuyCellThing(CellSlot slot, int item, int variant)
    {
        int price = GetCellPrice(slot, item, variant);
        bought.Add(GetCellKey(slot, item, 0));
        Buy(GetCellKey(slot, item, variant), price);
    }

    private CellVariant GetCellVariant(CellSlot slot, int item, int variant) { return cellSlots.Get(slot).items[item - 1].variants[variant]; }
    private string GetCellKey(CellSlot slot, int item, int variant) { return slot + "_" + cellSlots.Get(slot).items[item - 1].label + "_" + GetCellVariant(slot, item, variant).label; }

    private void LoadCell(List<CellThingData> things)
    {
        cell = cellSlots.CreateFirstLook();
        foreach (CellThingData thing in things)
        {
            if (!System.Enum.TryParse(thing.slot, out CellSlot slot)) continue;

            CellItemData[] items = cellSlots.Get(slot).items;
            int item = System.Array.FindIndex(items, other => other.label == thing.item);
            if (item < 0) continue;

            int variant = System.Array.FindIndex(items[item].variants, other => other.label == thing.variant);
            if (variant >= 0 && OwnsCellThing(slot, item + 1, variant)) cell.Set(slot, item + 1, variant);
        }
    }

    private void SaveCell(List<CellThingData> things)
    {
        things.Clear();
        for (int i = 0; i < CellLook.SlotCount; i++)
        {
            if (cell.items[i] == 0) continue;

            CellItemData item = cellSlots.Get((CellSlot)i).items[cell.items[i] - 1];
            things.Add(new CellThingData { slot = ((CellSlot)i).ToString(), item = item.label, variant = item.variants[cell.variants[i]].label });
        }
    }
    #endregion

    #region PERSISTENCE
    // The first time ever, you get the same plain prisoner as everyone
    public void LoadData(GameData data)
    {
        ProfileData saved = data.profileData;
        bool isUsable = saved.parts != null && saved.parts.Length == PrisonerLook.SlotCount && saved.colors != null && saved.colors.Length == PrisonerLook.ColorCount;
        PrisonerLook savedLook = new() { parts = saved.parts, colors = saved.colors };
        look = isUsable ? looks.KeepWhatExists(savedLook) : looks.firstLook; // A save from a newer version can have pieces this one doesn't
        playerName = saved.name;
        bought.Clear();
        bought.UnionWith(saved.bought);
        TakeOffUnowned();
        LoadCell(saved.cellThings);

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
        SaveCell(data.profileData.cellThings);
        data.profileData.weaponPaints.Clear();
        for (int i = 0; i < weaponPaints.Length; i++)
        {
            if (weaponPaints[i] != 0) data.profileData.weaponPaints.Add(new WeaponPaintData { weapon = ((WeaponID)i).ToString(), paint = weaponPaints[i] });
        }
    }
    #endregion
}
