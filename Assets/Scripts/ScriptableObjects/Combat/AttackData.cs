using UnityEngine;

[CreateAssetMenu(fileName = "AttackData", menuName = "Scriptable Objects/Combat/AttackData")]
public class AttackData : ScriptableObject
{
    public Vector2 size = new(0.25f, 0.125f);
    public float damage = 25f;
    public float knockback = 12f;
    public float speed = 45f; // Units per second
    public float lifetime = 1.5f;
    public LayerMask solidLayers; // What stops it; players are always checked
}
