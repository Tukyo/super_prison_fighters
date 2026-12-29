using UnityEngine;

[CreateAssetMenu(fileName = "AttackData", menuName = "Scriptable Objects/Combat/AttackData")]
public class AttackData : ScriptableObject
{
    public AttackLookData look;
    public Vector2Int size = new(9, 4); // Pixels: length, thickness of what hits
    public float damage = 25f;
    public FloatRange pieceThrow = new(3f, 7f); // Speed it gives to what it cuts off
    public IntRange woundSize = new(4, 6); // Pixels across
    public IntRange woundReach = new(0, 4); // Pixels it goes in before it tears
    public IntRange woundDepth = new(1, 2); // Layers torn at its middle; one less around the edge
    public float speed = 45f; // Units per second
    public float lifetime = 1.5f;
    public LayerMask solidLayers; // What stops it; players are always checked
}
