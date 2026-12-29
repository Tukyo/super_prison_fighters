using UnityEngine;

[CreateAssetMenu(fileName = "AttackLookData", menuName = "Scriptable Objects/Combat/AttackLookData")]
public class AttackLookData : ScriptableObject
{
    [Header("Bullet")]
    public Color bulletColor = Color.yellow;
    public Vector2Int bulletSize = new(18, 2); // Pixels: length, thickness

    [Header("Impact")]
    public float impactStrength = 1f; // How many pieces it knocks off a surface, and how hard
}
