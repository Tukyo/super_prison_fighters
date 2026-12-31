using UnityEngine;

/// <summary>
/// What an arena sounds like when nothing happens. Each arena's scene has one, with its own sound.
/// </summary>
public class ArenaAmbience : MonoBehaviour
{
    [SerializeField] private SoundID sound = SoundID.None;
    [SerializeField] private AudioConfig config;

    private AudioSource playing;

    void Start() { playing = AudioManager.Instance.FadeInLoop(sound, config.ambienceFadeTime); }

    void OnDestroy()
    {
        bool canStop = playing != null && AudioManager.Instance != null;
        if (canStop) AudioManager.Instance.StopOne(playing, config.ambienceFadeTime);
    }
}
