using UnityEngine;

/// <summary>
/// A small drawing that can fall into the loose matter, such as a shell. It stays in one piece until something hits it.
/// </summary>
[CreateAssetMenu(fileName = "LoosePieceData", menuName = "Scriptable Objects/Matter/LoosePieceData")]
public class LoosePieceData : ScriptableObject
{
    public MaterialID material; // How it flies, lands and sounds
    public Vector2Int size; // Pixels, 7 at most
    public Color32[] pixels; // Row by row from the bottom. Without alpha is empty
}
