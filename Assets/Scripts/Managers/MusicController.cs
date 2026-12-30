using UnityEngine;

/// <summary>
/// Picks the music for what is showing. Sits next to the AudioManager.
/// </summary>
[RequireComponent(typeof(AudioManager))]
public class MusicController : MonoBehaviour
{
    [SerializeField] private AudioConfig config;

    void OnEnable() { GameManager.OnApplicationStateChanged += HandleApplicationStateChanged; }
    void OnDisable() { GameManager.OnApplicationStateChanged -= HandleApplicationStateChanged; }

    // The theme goes on from the title into your cell
    private void HandleApplicationStateChanged(ApplicationState newState)
    {
        bool isWanted = newState == ApplicationState.Title || newState == ApplicationState.Menu;
        bool isPlaying = AudioManager.Instance.IsPlaying(SoundID.Main_Menu_Theme);
        if (isWanted && !isPlaying) AudioManager.Instance.Play(SoundID.Main_Menu_Theme);
        if (!isWanted && isPlaying) AudioManager.Instance.Stop(SoundID.Main_Menu_Theme, config.musicStopTime);
    }
}
