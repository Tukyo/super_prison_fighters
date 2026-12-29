using UnityEngine;

[CreateAssetMenu(fileName = "AttackData", menuName = "Scriptable Objects/Combat/AttackData")]
public class AttackData : ScriptableObject
{
    public AttackLookData look;
    public Vector2Int size = new(9, 4); // Pixels: length, thickness of what hits
    public float damage = 25f;
    public float knockback = 12f;
    public float speed = 45f; // Units per second
    public float lifetime = 1.5f;
    public LayerMask solidLayers; // What stops it; players are always checked
}
