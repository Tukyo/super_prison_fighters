using UnityEngine;

[System.Serializable]
public struct PixelColors
{
    public Color dark;
    public Color mid;
    public Color light;
    public Color bright;
}

[CreateAssetMenu(fileName = "PlayerLookConfig", menuName = "Scriptable Objects/Entity/Player/PlayerLookConfig")]
public class PlayerLookConfig : ScriptableObject
{
    [Header("Jumpsuits")]
    public PixelColors[] jumpsuits; // In the order players joined
    public PixelColors dummyJumpsuit;

    [Header("Body")]
    public PixelColors[] ramps; // In the order of PixelRamp; each player's jumpsuit replaces the first
    public float shoulderHeight = 0.277778f; // Above the body's centre; arms turn around it and shots start from it

    public PixelColors GetJumpsuit(int playerIndex) { return jumpsuits[playerIndex % jumpsuits.Length]; }
}
