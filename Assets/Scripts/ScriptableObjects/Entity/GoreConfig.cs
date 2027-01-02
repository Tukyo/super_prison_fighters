using UnityEngine;

[CreateAssetMenu(fileName = "GoreConfig", menuName = "Scriptable Objects/Entity/GoreConfig")]
public class GoreConfig : ScriptableObject
{
    [Header("References")]
    public MatterConfig matter; // How everything flies
    public MaterialRegistry materials; // How tough flesh, bone and organs are

    [Header("Hitting A Wall")]
    // Holes torn all over him when he flies into one much too fast
    public IntRange crashWounds = new(7, 9);
    public IntRange crashSize = new(9, 13); // Pixels across
    public int crashDepth = 5;
    public float crashThrow = 9f; // Speed the pieces bounce back with
    public FloatRange crashBounce = new(0f, 16f); // The same for the bits
    public FloatRange crashLift = new(0f, 10f); // And up

    [Header("Severed Pieces")]
    public SeveredPiece piecePrefab;
    public LayerMask pieceLayersToHit = 832; // What one on a bullet gets pinned to
    public int smallestPiece = 4; // Pixels; anything smaller falls off as loose matter
    [Range(0f, 1f)] public float pieceBounciness = 0.25f;
    [Range(0f, 1f)] public float pieceFriction = 0.45f;
    public FloatRange pieceSpin = new(-500f, 500f); // Degrees per second
    public float pieceSmoothing = 22f; // For everyone but the host; higher follows closer

    [Header("Limp Bodies")]
    public float limpDamping = 1.2f; // How much bones resist swinging
    [Range(0f, 1f)] public float deathThrow = 0.5f; // Part of the killing shot's throw the body gets

    public float toppleSpeed = 3.2f; // Units per second his head goes over with when he dies. His feet stay where they are
    public float stiffTime = 0.5f; // Seconds his legs still hold him straight, so he falls over instead of folding up
    public float stiffness = 60f; // How hard they do

    [Header("Coming To Rest")]
    // Once nothing has moved farther than this for a while, it locks in place
    public float restPixels = 1.5f;
    public float restDegrees = 8f;
    public float restDelay = 0.5f;
    public float restImpatience = 0.8f; // How much more it may move for each second it hasn't settled

    // How many of PixelBody's layers a pixel has lost. Damage 1 only takes what he wears, and skin always takes 1 more
    public int GetLayersGone(int damage, MaterialID inside)
    {
        if (damage < 1) return 0;
        if (damage < 2) return PixelBody.SkinDepth;
        int muscle = 2 + materials.Get(MaterialID.Flesh).toughness;
        if (damage < muscle) return PixelBody.SkinDepth + 1;
        return damage < muscle + materials.Get(inside).toughness ? PixelBody.SkinDepth + 2 : PixelBody.LayerCount;
    }
}
