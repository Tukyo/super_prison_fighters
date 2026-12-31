using UnityEngine;

/// <summary>
/// One person's voice.
/// </summary>
[CreateAssetMenu(fileName = "VoiceData", menuName = "Scriptable Objects/Entity/Player/VoiceData")]
public class VoiceData : ScriptableObject
{
    public SoundID hurtLight = SoundID.None;
    public SoundID hurtHeavy = SoundID.None;
    public SoundID death = SoundID.None;
}
