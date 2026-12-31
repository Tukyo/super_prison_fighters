using UnityEngine;

[CreateAssetMenu(fileName = "AttackData", menuName = "Scriptable Objects/Combat/AttackData")]
public class AttackData : ScriptableObject
{
    public AttackLookData look;
    public HitSoundData hitSounds; // For punches, kicks, swings and throws
    public Vector2Int size = new(9, 4); // Pixels: length, thickness of what hits
    public bool isBlunt; // Never cuts. Getting hit costs him blood instead
    public FloatRange pieceThrow = new(3f, 7f); // Speed it gives to what it cuts off
    public IntRange woundSize = new(4, 6); // Pixels across
    public IntRange woundReach = new(0, 4); // Pixels it goes in before it tears
    public IntRange woundDepth = new(1, 2); // Layers torn at its middle; one less around the edge
    public int sliceWidth; // For blades: a cut this thin and as long as the wound size, instead of a hole. 0 for a hole
    public float sliceTilt = 18f; // Degrees it can go off to either side
    public float speed = 45f; // Units per second, when it leaves the gun. It hits harder when it's faster than this, and softer once air has slowed it down
    public float airResistance = 0.006f; // Part of its speed lost with each unit it flies. More for something light
    public float lifetime = 1.5f;
    public LayerMask solidLayers; // What stops it; players are always checked

    [Header("Blunt Only")]
    public int bluntBleeding = 140; // Milliliters he spits out; he dies after losing 2,000
    public float headBleeding = 1.5f; // Times that for a hit to the head
    public float woundBleeding = 1.5f; // And for a hit on an open wound, which is where it comes out then
    public float push = 3.5f; // Speed it shoves him away with
    public bool isFoldingOver; // How a hit to the body looks: he folds over it, or snaps back from it
}
