using UnityEngine;
using UnityEngine.SceneManagement;

public enum ApplicationState
{
    Boot, // Anything that happens before the GameManager is live
    Splash,
    Title, // Waits for any button
    Menu, // Your cell, and the lobby
    Play // In an arena
}

/// <summary>
/// Knows which part of the game is showing, and tells everyone when that changes.
/// </summary>
public class GameManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private NetworkConfigData config;

    public static GameManager Instance { get; private set; }
    public static event System.Action<ApplicationState> OnApplicationStateChanged;

    private ApplicationState currentApplicationState = ApplicationState.Boot;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        SplashScreenController.OnSplashFinished += HandleSplashFinished;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    void Start()
    {
        if (currentApplicationState == ApplicationState.Boot) SetApplicationState(ApplicationState.Splash);
    }

    void OnDestroy()
    {
        if (Instance != this) return;

        SplashScreenController.OnSplashFinished -= HandleSplashFinished;
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        Instance = null;
    }

    public ApplicationState GetApplicationState() { return currentApplicationState; }

    public void SetApplicationState(ApplicationState newState)
    {
        if (currentApplicationState == newState) return;

        Debug.Log("ApplicationState: " + currentApplicationState + " -> " + newState);

        currentApplicationState = newState;
        OnApplicationStateChanged?.Invoke(newState);
    }

    private void HandleSplashFinished() { SetApplicationState(ApplicationState.Title); }

    // The menu's scene also loads at the very start, and then the splash comes first
    private void HandleSceneLoaded(Scene scene, LoadSceneMode loadMode)
    {
        if (scene.name == config.arenaScene) SetApplicationState(ApplicationState.Play);
        else if (currentApplicationState == ApplicationState.Play) SetApplicationState(ApplicationState.Menu);
    }
}
