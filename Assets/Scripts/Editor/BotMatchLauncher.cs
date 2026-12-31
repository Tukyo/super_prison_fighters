using Unity.Netcode;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Goes straight into a match with bots when the game isn't running yet, from any scene. The keys are the same as in play mode.
/// </summary>
public static class BotMatchLauncher
{
    private const string ArenaPath = "Assets/Scenes/Scene_Main.unity";
    private const string WaitingKey = "BotMatchLauncher.Waiting"; // Survives going into play mode

    private const int None = 0;
    private const int Watch = 1;
    private const int Fight = 2;

    [MenuItem("Bots/Watch Bots Fight _F8")]
    private static void StartWatching() { Launch(Watch); }

    [MenuItem("Bots/Fight Bots _F9")]
    private static void StartFighting() { Launch(Fight); }

    // While playing, RoundManagerEditor listens to these keys itself
    [MenuItem("Bots/Watch Bots Fight _F8", true)]
    [MenuItem("Bots/Fight Bots _F9", true)]
    private static bool CanLaunch() { return !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling; }

    private static void Launch(int mode)
    {
        SessionState.SetInt(WaitingKey, mode);
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ArenaPath);
        EditorApplication.EnterPlaymode();
    }

    [InitializeOnLoadMethod]
    private static void ListenForPlayMode()
    {
        EditorApplication.update -= StartWhenReady;
        EditorApplication.update += StartWhenReady;
        EditorApplication.playModeStateChanged -= HandlePlayMode;
        EditorApplication.playModeStateChanged += HandlePlayMode;
    }

    // Pressing play normally starts in the open scene again
    private static void HandlePlayMode(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredEditMode) return;

        SessionState.SetInt(WaitingKey, None);
        EditorSceneManager.playModeStartScene = null;
    }

    private static void StartWhenReady()
    {
        if (!Application.isPlaying) return;

        int mode = SessionState.GetInt(WaitingKey, None);
        if (mode == None) return;

        bool isHosting = NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer && NetworkManager.Singleton.LocalClient?.PlayerObject != null;
        if (!isHosting || RoundManager.Instance == null) return;

        SessionState.SetInt(WaitingKey, None);
        RoundManagerEditor.StartBots(mode == Watch);
    }
}
