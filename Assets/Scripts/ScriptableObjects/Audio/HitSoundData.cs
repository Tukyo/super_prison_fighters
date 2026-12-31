using UnityEngine;

/// <summary>
/// What an attack sounds like on everything it can hit. A surface that isn't listed is silent.
/// </summary>
[CreateAssetMenu(fileName = "HitSoundData", menuName = "Scriptable Objects/Audio/HitSoundData")]
public class HitSoundData : ScriptableObject
{
    [System.Serializable]
    public struct Entry
    {
        public MaterialID surface;
        public SoundID sound;
    }

    public Entry[] entries;
    public SoundID ricochet = SoundID.None; // When it bounces off instead

    public SoundID Get(MaterialID surface)
    {
        foreach (Entry entry in entries)
        {
            if (entry.surface == surface) return entry.sound;
        }

        return SoundID.None;
    }
}
