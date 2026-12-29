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
    public int maxPieces = 1000; // Only for speed; the oldest goes first
    public float pieceGravity = 45f;
    [Range(0f, 1f)] public float pieceBounciness = 0.25f;
    [Range(0f, 1f)] public float pieceFriction = 0.6f;
    public FloatRange pieceSpin = new(-500f, 500f); // Degrees per second
    public float pieceSmoothing = 22f; // For everyone but the host; higher follows closer

    [Header("Limp Bodies")]
    public float limpDamping = 2.5f; // How much bones resist swinging
    [Range(0f, 1f)] public float deathThrow = 0.5f; // Part of the killing shot's throw the body gets

    [Header("Coming To Rest")]
    // Once nothing has moved farther than this for a while, it locks in place
    public float restPixels = 1.5f;
    public float restDegrees = 8f;
    public float restDelay = 0.5f;
    public float restImpatience = 0.8f; // How much more it may move for each second it hasn't settled

    // 0 untouched, 1 skin gone, 2 muscle gone, 3 nothing left
    public int GetLayersGone(int damage)
    {
        if (damage < 1) return 0;
        if (damage < 1 + muscleToughness) return 1;
        return damage < 1 + muscleToughness + boneToughness ? 2 : 3;
    }
}
