using UnityEngine;

/// <summary>
/// Your own prisoner and name, kept on this PC between games.
/// </summary>
public static class PlayerProfile
{
    [System.Serializable]
    private struct SavedProfile
    {
        public string name;
        public byte[] parts;
        public Color32[] colors;
    }

    public const int LongestName = 6; // What fits on the placard

    private const string SaveKey = "PlayerProfile";

    public static bool IsLoaded { get; private set; }
    public static string Name { get; private set; } = "";
    public static PrisonerLook Look { get; private set; }

    // Statics survive between plays in the editor
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Forget()
    {
        IsLoaded = false;
        Name = "";
    }

    // The first time ever, you get the same plain prisoner as everyone
    public static void Load(PlayerLookConfig config)
    {
        if (IsLoaded) return;

        SavedProfile saved = JsonUtility.FromJson<SavedProfile>(PlayerPrefs.GetString(GetKey(), "{}"));
        bool isUsable = saved.parts != null && saved.parts.Length == PrisonerLook.SlotCount && saved.colors != null && saved.colors.Length == PrisonerLook.ColorCount;
        Look = isUsable ? new PrisonerLook { parts = saved.parts, colors = saved.colors } : config.firstLook;
        Name = saved.name ?? "";
        IsLoaded = true;
    }

    public static void Save(PrisonerLook newLook, string newName)
    {
        Look = newLook;
        Name = newName;
        SavedProfile saved = new() { name = Name, parts = Look.parts, colors = Look.colors };
        PlayerPrefs.SetString(GetKey(), JsonUtility.ToJson(saved));
        PlayerPrefs.Save();
    }

    // Extra players in the editor share the same saves, so they get their own
    private static string GetKey()
    {
#if UNITY_EDITOR
        if (!Unity.Multiplayer.Playmode.CurrentPlayer.IsMainEditor) return SaveKey + "_Extra";
#endif
        return SaveKey;
    }
}
