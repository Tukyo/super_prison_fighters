using UnityEngine;

[System.Serializable]
public struct PixelColors
{
    public Color dark;
    public Color mid;
    public Color light;
    public Color bright;

    // 0 is the darkest
    public readonly Color Get(int shade) { return shade == 0 ? dark : shade == 1 ? mid : shade == 2 ? light : bright; }
}

[CreateAssetMenu(fileName = "PlayerLookConfig", menuName = "Scriptable Objects/Entity/Player/PlayerLookConfig")]
public class PlayerLookConfig : ScriptableObject
{
    [Header("Your Prisoner")]
    public bool isRandom = true; // A new look every time you join, instead of the one below
    [HideInInspector] public PrisonerLook myLook; // Edited with the pickers under this
    [HideInInspector] public PrisonerLook firstLook; // What a new player starts with in the menu. Also edited there

    [Header("References")]
    public BodyPartRegistry parts;

    [Header("Random Prisoners")]
    [Range(0f, 1f)] public float bareChance = 0.55f; // That an accessory or a tattoo is left out
    public Color[] skinColors;
    public Color[] hairColors;
    public Color[] jumpsuitColors;
    public Color[] crowdJumpsuitColors; // Plainer, so fighters stand out
    public Color[] undergarmentColors;
    public Color[] tattooColors;
    public Color[] accessoryColors; // Shoes and gloves too

    [Header("Body")]
    public PixelColors[] ramps; // In the order of PixelRamp, then the fixed details. What a prisoner picks replaces its own
    public PixelColors crust = new() { dark = new Color32(40, 8, 12, 255), mid = new Color32(84, 20, 18, 255), light = new Color32(128, 38, 26, 255), bright = new Color32(184, 82, 50, 255) }; // Hardened blood, over a wound
    public PixelColors needle = new() { dark = new Color32(70, 6, 12, 255), mid = new Color32(112, 12, 20, 255), light = new Color32(156, 24, 30, 255), bright = new Color32(206, 64, 62, 255) }; // And stuck in someone
    public int emberShade; // The glowing tip of a cigarette
    public int shoulderHeight = 10; // Pixels above the body's centre; arms turn around it and shots start from it
    public int crouchShoulderHeight = -1; // The same while crouched or sliding
    public int nameGap = 10; // Pixels between the top of his head and his name; leaves room for tall hair and hats

    // What was picked in the menu comes first. The settings above are for starting in an arena directly
    public PrisonerLook GetMyLook()
    {
        if (ProfileManager.Instance != null) return ProfileManager.Instance.GetLook();
        return isRandom ? PrisonerLook.CreateRandom(this) : myLook;
    }

    // Another player's look can come from another version of the game. A piece this one doesn't have is left off, and a color
    // that's missing is the one everyone starts with
    public PrisonerLook KeepWhatExists(PrisonerLook sent)
    {
        PrisonerLook look = new() { parts = new byte[PrisonerLook.SlotCount], colors = (Color32[])firstLook.colors.Clone() };
        for (int i = 0; i < look.parts.Length && i < sent.parts.Length; i++)
        {
            if (sent.parts[i] <= parts.Count((LookSlot)i)) look.parts[i] = sent.parts[i];
        }

        for (int i = 0; i < look.colors.Length && i < sent.colors.Length; i++) look.colors[i] = sent.colors[i];
        return look;
    }

    // What you can pick from for each color
    public Color[] GetChoices(LookColor color)
    {
        switch (color)
        {
            case LookColor.Skin: return skinColors;
            case LookColor.Hair: return hairColors;
            case LookColor.Jumpsuit: return jumpsuitColors;
            case LookColor.Undergarments: return undergarmentColors;
            case LookColor.Tattoos: return tattooColors;
            default: return accessoryColors;
        }
    }

    /// <summary>
    /// Four shades of a color, the way the drawings are shaded.
    /// </summary>
    public static PixelColors CreateRamp(Color color)
    {
        Color.RGBToHSV(color, out float hue, out float saturation, out float value);
        return new PixelColors
        {
            dark = Color.HSVToRGB(hue, Mathf.Clamp01(saturation * 1.08f), value * 0.55f),
            mid = Color.HSVToRGB(hue, Mathf.Clamp01(saturation * 1.04f), value * 0.79f),
            light = color,
            bright = Color.Lerp(color, Color.white, 0.24f)
        };
    }
}
