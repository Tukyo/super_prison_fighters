using System.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Plays the whole gate with made up scores, without a round. In play mode, for whoever hosts: F11, as often as you like.
/// </summary>
[CustomEditor(typeof(GateManager))]
public class GateManagerEditor : Editor
{
    private static int run; // Starting another one ends the one before

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);

        if (!CanShow())
        {
            EditorGUILayout.HelpBox("Host a game in Play Mode to show editor controls.", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("Without A Round", EditorStyles.boldLabel);
        if (GUILayout.Button("Show The Whole Gate (F11)")) Show((GateManager)target);
    }

    // Not in the middle of a match, which uses it too
    private static bool CanShow()
    {
        bool isHosting = Application.isPlaying && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        return isHosting && (RoundManager.Instance == null || RoundManager.Instance.GetPhase() == RoundPhase.Alone);
    }

    private static void Show(GateManager gate) { gate.StartCoroutine(ShowRoutine(gate, ++run)); }

    // The score, a new mark, the title, and everyone crossed out one by one
    private static IEnumerator ShowRoutine(GateManager gate, int thisRun)
    {
        ScoreData[] scores =
        {
            new() { name = "TUKYO", color = new Color32(230, 120, 40, 255), wins = 3, isWinner = true },
            new() { name = "BOT 1", color = new Color32(70, 120, 220, 255), wins = 2 },
            new() { name = "BOT 2", color = new Color32(80, 180, 90, 255), wins = 1 }
        };

        GateConfig config = gate.GetConfig();
        gate.ShowScore(scores, 7, false, 0);
        gate.StartPicking(scores);
        yield return new WaitForSeconds(config.GetScoreTime(false) + config.wipeTime + config.eraserTime * 2.6f + config.writeTime);

        for (int i = 0; i < scores.Length; i++)
        {
            yield return new WaitForSeconds(0.6f);
            if (thisRun != run) yield break;

            gate.MarkPicked(i);
        }

        yield return new WaitForSeconds(1f);
        if (thisRun == run) gate.EndPicking();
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
        if (!Keyboard.current.f11Key.wasPressedThisFrame || !CanShow()) return;

        GateManager gate = FindFirstObjectByType<GateManager>();
        if (gate != null) Show(gate);
    }
}
