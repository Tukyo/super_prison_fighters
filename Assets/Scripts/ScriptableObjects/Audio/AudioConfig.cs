using UnityEngine;

[CreateAssetMenu(fileName = "AudioConfig", menuName = "Scriptable Objects/Audio/AudioConfig")]
public class AudioConfig : ScriptableObject
{
    [Header("Volume")]
    [Range(0f, 1f)] public float master = 1f;
    [Range(0f, 1f)] public float music = 1f;
    [Range(0f, 1f)] public float effects = 1f;

    [Header("Collisions")]
    public MaterialID[] softSurfaces = { MaterialID.Cloth, MaterialID.Flesh, MaterialID.Organ };

    [Header("Mixing")]
    [Range(0f, 1f)] public float sideAmount = 0.6f; // How far to one side a sound at the edge of the screen comes from
    public float musicStopTime = 2f; // Seconds
    public float ambienceFadeTime = 2f; // Seconds, in and out
    public float recordStartTime = 1.4f; // Seconds until a record is up to speed

    public float GetVolume(SoundCategory category)
    {
        return master * (category == SoundCategory.Music ? music : effects);
    }
}
