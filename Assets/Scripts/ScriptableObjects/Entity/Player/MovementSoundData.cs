using UnityEngine;

/// <summary>
/// What moving over one kind of ground sounds like. None is silent.
/// </summary>
[CreateAssetMenu(fileName = "MovementSoundData", menuName = "Scriptable Objects/Entity/Player/MovementSoundData")]
public class MovementSoundData : ScriptableObject
{
    public SoundID run = SoundID.None; // Also for jumping and landing: his feet are what you hear
    public SoundID walk = SoundID.None; // While crouched
    public SoundID vault = SoundID.None; // Climbing onto a ledge
    public SoundID slide = SoundID.None; // Loops, for as long as he slides over it or down it
    public SoundID bodyFall = SoundID.None; // Someone who died
}
