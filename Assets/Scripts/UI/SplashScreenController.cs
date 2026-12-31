using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

/// <summary>
/// Plays the splash video over everything, at the screen's full resolution. Any button skips it.
/// </summary>
public class SplashScreenController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private VideoPlayer videoPlayer;
    [SerializeField] private RawImage image;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private MenuConfig config;

    public static event System.Action OnSplashFinished;

    private InputAction anyKeyAction;
    private bool isPlaying; // From the start of the splash until its video ends or is skipped

    void OnEnable()
    {
        GameManager.OnApplicationStateChanged += HandleApplicationStateChanged;
        videoPlayer.prepareCompleted += HandleVideoPrepared;
        videoPlayer.loopPointReached += HandleVideoFinished;
    }

    void OnDisable()
    {
        GameManager.OnApplicationStateChanged -= HandleApplicationStateChanged;
        videoPlayer.prepareCompleted -= HandleVideoPrepared;
        videoPlayer.loopPointReached -= HandleVideoFinished;
        if (anyKeyAction != null) anyKeyAction.performed -= HandleAnyKey;
    }

    #region EVENTS
    private void HandleApplicationStateChanged(ApplicationState newState)
    {
        if (newState == ApplicationState.Splash) Play();
    }

    private void HandleVideoPrepared(VideoPlayer source)
    {
        if (!isPlaying) return; // Skipped while still preparing

        image.enabled = true;
        videoPlayer.Play();
        AudioManager.Instance.Play(SoundID.Splash);
    }

    private void HandleVideoFinished(VideoPlayer source) { Finish(); }
    private void HandleAnyKey(InputAction.CallbackContext context) { Finish(); }
    #endregion

    private void Play()
    {
        isPlaying = true;
        image.enabled = false; // Black until the video is ready
        canvasGroup.alpha = 1f;
        videoPlayer.Prepare();

        anyKeyAction = InputManager.Get("Global/AnyKey");
        anyKeyAction.performed += HandleAnyKey;
    }

    private void Finish()
    {
        if (!isPlaying) return;

        isPlaying = false;
        anyKeyAction.performed -= HandleAnyKey;

        videoPlayer.Pause(); // Holds the picture, so there is something to fade
        AudioManager.Instance.Stop(SoundID.Splash, config.splashFadeTime);
        StartCoroutine(FadeOut());

        OnSplashFinished?.Invoke();
    }

    private IEnumerator FadeOut()
    {
        float time = 0f;
        while (time < config.splashFadeTime)
        {
            time += Time.unscaledDeltaTime;
            canvasGroup.alpha = 1f - Mathf.Clamp01(time / config.splashFadeTime);
            yield return null;
        }

        videoPlayer.Stop();
        videoPlayer.targetTexture.Release(); // Or the next splash would start on this one's last picture
    }
}
