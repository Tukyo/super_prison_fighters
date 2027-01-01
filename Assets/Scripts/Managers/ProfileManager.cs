using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Your own prisoner and name, and the pieces you bought for him. Kept between games.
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

    public void Buy(LookSlot slot, int number)
    {
        bought.Add(GetKey(slot, number));
        CigaretteManager.Instance.Add(-GetPrice(slot, number)); // Saves both
    }

    public void LoseEverythingBought()
    {
        bought.Clear();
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
    }

    public void SaveData(GameData data)
    {
        data.profileData.name = playerName;
        data.profileData.parts = look.parts;
        data.profileData.colors = look.colors;
        data.profileData.bought = new List<string>(bought);
    }
    #endregion
}
