using UnityEngine;

[CreateAssetMenu(fileName = "GoreConfig", menuName = "Scriptable Objects/Entity/GoreConfig")]
public class GoreConfig : ScriptableObject
{
    [Header("Toughness")]
    // Wound depth it takes to get through a layer. Skin and clothes always take 1
    public int muscleToughness = 1;
    public int boneToughness = 2;

    // 0 untouched, 1 skin gone, 2 muscle gone, 3 nothing left
    public int GetLayersGone(int damage)
    {
        if (damage < 1) return 0;
        if (damage < 1 + muscleToughness) return 1;
        return damage < 1 + muscleToughness + boneToughness ? 2 : 3;
    }
}
