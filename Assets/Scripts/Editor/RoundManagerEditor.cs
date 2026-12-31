using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// The score, and matches with bots, for whoever hosts. In play mode:
/// F8 watch bots fight each other (one more, in your place), F9 fight them yourself, F10 back to normal.
/// </summary>
[CustomEditor(typeof(RoundManager))]
public class RoundManagerEditor : Editor
{
    private static int botCount = 3;
    private static float speed = 1f;

    public override bool RequiresConstantRepaint() { return Application.isPlaying; }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);

        RoundManager manager = (RoundManager)target;
        bool isHosting = Application.isPlaying && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        if (!isHosting)
        {
            EditorGUILayout.HelpBox("Host a game in Play Mode to see the score.", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("Now", manager.GetPhase().ToString());
        EditorGUILayout.LabelField("Round", manager.GetRound().ToString());
        foreach (KeyValuePair<ulong, int> side in manager.GetWins()) EditorGUILayout.LabelField(GetName(side.Key), side.Value.ToString());

        bool isCounting = EditorGUILayout.Toggle("Dummies Count As Players", manager.IsCountingDummies());
        if (isCounting != manager.IsCountingDummies()) manager.SetCountingDummies(isCounting);

        GUILayout.Space(10);
        DrawBotSection(manager);
    }

    private static void DrawBotSection(RoundManager manager)
    {
        EditorGUILayout.LabelField("Bot Match", EditorStyles.boldLabel);
        IReadOnlyList<float> times = manager.GetRoundTimes();
        if (times.Count > 0) EditorGUILayout.LabelField("Rounds So Far", times.Count + ", " + GetAverage(times).ToString("0.0") + " seconds on average");

        speed = EditorGUILayout.Slider("Speed", speed, 0.25f, 4f);
        if (manager.IsHostWatching()) Time.timeScale = speed;

        botCount = EditorGUILayout.IntSlider("Bots Against Me", botCount, 1, 7);
        if (GUILayout.Button("Watch " + (botCount + 1) + " Fight (F8)")) StartBots(true);
        if (GUILayout.Button("Fight Them Myself (F9)")) StartBots(false);
        if (GUILayout.Button("Back To Normal (F10)")) StopBots(manager);
    }

    private static float GetAverage(IReadOnlyList<float> times)
    {
        float sum = 0f;
        foreach (float time in times) sum += time;
        return sum / times.Count;
    }

    // As many as set in the Inspector
    public static void StartBots(bool isWatching) { StartMatch(RoundManager.Instance, isWatching ? botCount + 1 : botCount, isWatching); }

    // When a match is over, the next one starts by itself
    public static void StartMatch(RoundManager manager, int count, bool isWatching)
    {
        if (!isWatching) Time.timeScale = 1f;
        PlayerDummyControllerEditor.ClearDummies();
        PlayerDummyControllerEditor.ClearBodies();
        manager.StartOver();
        manager.SetHostWatching(isWatching);
        manager.SetCountingDummies(true);
        for (int i = 0; i < count; i++)
        {
            PlayerDummyController bot = PlayerDummyControllerEditor.Spawn(DummyBehaviour.Fight, LevelManager.GetSpawnPoint(i));
            bot.name = "Bot_" + (i + 1);
        }

        manager.SitEveryoneOut();
    }

    [InitializeOnLoadMethod]
    private static void ListenForKeys()
    {
        InputSystem.onAfterUpdate -= ReadKeys;
        InputSystem.onAfterUpdate += ReadKeys;
    }

    private static void ReadKeys()
    {
        if (!Application.isPlaying || InputState.currentUpdateType != InputUpdateType.Dynamic || Keyboard.current == null) return;
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || RoundManager.Instance == null) return;

        if (Keyboard.current.f8Key.wasPressedThisFrame) StartBots(true);
        if (Keyboard.current.f9Key.wasPressedThisFrame) StartBots(false);
        if (Keyboard.current.f10Key.wasPressedThisFrame) StopBots(RoundManager.Instance);
    }

    private static void StopBots(RoundManager manager)
    {
        Time.timeScale = 1f;
        PlayerDummyControllerEditor.ClearDummies();
        manager.SetCountingDummies(false);
        manager.StartOver();
        manager.SetHostWatching(false);
    }

    private static string GetName(ulong side)
    {
        bool isHere = NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(side, out NetworkObject fighter);
        if (!isHere) return "Someone who left";
        return fighter.IsOwnedByServer && fighter.TryGetComponent(out PlayerDummyController _) ? fighter.name + " " + side : "Player " + (fighter.OwnerClientId + 1);
    }
}
