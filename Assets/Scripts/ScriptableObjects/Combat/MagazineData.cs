using UnityEngine;

/// <summary>
/// What bullets come in. Different weapons can take the same one.
/// </summary>
[CreateAssetMenu(fileName = "MagazineData", menuName = "Scriptable Objects/Combat/MagazineData")]
public class MagazineData : ScriptableObject
{
    public MagazineKind kind; // Which one on his belt fits
    [Range(1, 255)] public int size = 12; // Bullets
    public LoosePieceData[] looks; // From empty to full

    public LoosePieceData GetLook(int bullets)
    {
        int fullest = looks.Length - 1;
        return looks[Mathf.Clamp(Mathf.CeilToInt(bullets * fullest / (float)size), 0, fullest)];
    }
}
