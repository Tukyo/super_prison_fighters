using UnityEngine;

public enum SoundCategory { Music, Effects }

[CreateAssetMenu(fileName = "SoundData", menuName = "Scriptable Objects/Audio/SoundData")]
public class SoundData : ScriptableObject
{
    public AudioClip[] clips; // Different takes of the same sound. A random one plays each time
    public SoundCategory category;
    [Range(0f, 1f)] public float volume = 1f;
    public FloatRange pitch = new(1f, 1f); // 1 is as it was recorded
    [Min(0)] public int mostAtOnce; // Any more are left out; 0 for no limit
    public bool isLooping;
    public bool isRecord; // Gets up to speed when it starts and slows down when it stops, like on a turntable
}
