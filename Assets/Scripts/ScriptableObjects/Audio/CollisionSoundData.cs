using UnityEngine;

/// <summary>
/// What something sounds like when it hits something else. The other thing decides whether that's hard or soft.
/// </summary>
[CreateAssetMenu(fileName = "CollisionSoundData", menuName = "Scriptable Objects/Audio/CollisionSoundData")]
public class CollisionSoundData : ScriptableObject
{
    public SoundID hard = SoundID.None;
    public SoundID soft = SoundID.None;
    public FloatRange speeds = new(3f, 14f); // Units per second. Slower is silent, faster is as loud as it gets
    [Min(1)] public int mostAtOnce = 6; // More than that is only noise
    public float shortestPause = 0.03f; // Seconds between two of them
}
