using UnityEngine;

[CreateAssetMenu(fileName = "GoreConfig", menuName = "Scriptable Objects/Entity/GoreConfig")]
public class GoreConfig : ScriptableObject
{
    [Header("Toughness")]
    // Wound depth it takes to get through a layer. Skin and clothes always take 1
    public int muscleToughness = 1;
    public int boneToughness = 2;

    [Header("Severed Pieces")]
    public SeveredPiece piecePrefab;
    public int smallestPiece = 4; // Pixels; anything smaller is just gone
    public int maxPieces = 40; // The oldest goes first
    public float pieceLifetime = 25f; // Seconds
    public float pieceGravity = 45f;
    [Range(0f, 1f)] public float pieceBounciness = 0.25f;
    [Range(0f, 1f)] public float pieceFriction = 0.6f;
    public FloatRange pieceSpin = new(-500f, 500f); // Degrees per second

    // 0 untouched, 1 skin gone, 2 muscle gone, 3 nothing left
    public int GetLayersGone(int damage)
    {
        if (damage < 1) return 0;
        if (damage < 1 + muscleToughness) return 1;
        return damage < 1 + muscleToughness + boneToughness ? 2 : 3;
    }
}
