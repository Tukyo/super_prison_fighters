using UnityEngine;

// Which bus of the mixer it goes through. AudioConfig has the group for each
public enum SoundCategory
{
    Music,
    Effects,
    Ambience,
    Impacts // Effects big enough to push the music down
}

[CreateAssetMenu(fileName = "SoundData", menuName = "Scriptable Objects/Audio/SoundData")]
public class SoundData : ScriptableObject
{
    public AudioClip[] clips; // Different takes of the same sound. A random one plays each time
    public SoundCategory category;
    [Range(0f, 1f)] public float volume = 1f;
    public FloatRange pitch = new(1f, 1f); // 1 is as it was recorded
    [Min(0)] public int mostAtOnce; // Any more are left out; 0 for no limit
    [Min(0f)] public float fadeInTime; // Seconds, for what would be too sudden
    public bool isLooping;
    [Min(0f)] public float beatsPerMinute; // For music, with a beat right at its start. 0 for none
    public bool isRecord; // Gets up to speed when it starts and slows down when it stops, like on a turntable
}
