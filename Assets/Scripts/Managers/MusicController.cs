using UnityEngine;

/// <summary>
/// Picks the music for what is showing. Sits next to the AudioManager.
/// </summary>
[RequireComponent(typeof(AudioManager))]
public class MusicController : MonoBehaviour
{
    [SerializeField] private AudioConfig config;

    void OnEnable()
    {
        GameManager.OnApplicationStateChanged += HandleApplicationStateChanged;
        TitleStamp.OnHit += StartTheme;
    }

    void OnDisable()
    {
        GameManager.OnApplicationStateChanged -= HandleApplicationStateChanged;
        TitleStamp.OnHit -= StartTheme;
    }

    // It starts when the title slams into the wall, and goes on into your cell. Coming back from a fight there's no title
    private void HandleApplicationStateChanged(ApplicationState newState)
    {
        if (newState == ApplicationState.Title) return;

        if (newState == ApplicationState.Menu) StartTheme();
        else if (AudioManager.Instance.IsPlaying(SoundID.Main_Menu_Theme)) AudioManager.Instance.Stop(SoundID.Main_Menu_Theme, config.musicStopTime);
    }

    private void StartTheme()
    {
        if (!AudioManager.Instance.IsPlaying(SoundID.Main_Menu_Theme)) AudioManager.Instance.Play(SoundID.Main_Menu_Theme);
    }
}
