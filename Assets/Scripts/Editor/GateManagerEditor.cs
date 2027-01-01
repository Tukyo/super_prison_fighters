using System.Collections;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Plays the whole gate with made up scores, without a round. In play mode, for whoever hosts: F11 deals you real cards, and Shift + F11
/// crosses out the others while they pick. As often as you like.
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
        if (GUILayout.Button("Pick A Card (F11)")) Show((GateManager)target, true);
        if (GUILayout.Button("Wait For The Others (Shift + F11)")) Show((GateManager)target, false);
    }

    // Not in the middle of a match, which uses it too
    private static bool CanShow()
    {
        bool isHosting = Application.isPlaying && NetworkManager.Singleton != null && NetworkManager.Singleton.IsServer;
        return isHosting && (RoundManager.Instance == null || RoundManager.Instance.GetPhase() == RoundPhase.Alone);
    }

    private static void Show(GateManager gate, bool isDealt) { gate.StartCoroutine(ShowRoutine(gate, isDealt, ++run)); }

    // The score, a new mark, the title, and then cards to pick from or everyone crossed out one by one
    private static IEnumerator ShowRoutine(GateManager gate, bool isDealt, int thisRun)
    {
        ScoreData[] scores =
        {
            new() { name = "TUKYO", color = new Color32(230, 120, 40, 255), wins = 3, isWinner = true },
            new() { name = "BOT 1", color = new Color32(70, 120, 220, 255), wins = 2 },
            new() { name = "BOT 2", color = new Color32(80, 180, 90, 255), wins = 1 }
        };

        GateConfig config = gate.GetConfig();
        gate.ShowScore(scores, 7, false, 0);
        PlayerCardController mine = isDealt ? FindMine() : null;
        if (mine != null) mine.Deal();
        gate.StartPicking(scores);
        if (mine != null)
        {
            while (mine != null && mine.HasToPick() && thisRun == run) yield return null;

            yield return new WaitForSeconds(config.afterPickTime);
            if (thisRun == run) gate.EndPicking();
            yield break;
        }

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

    private static PlayerCardController FindMine()
    {
        PlayerNetworkController player = PlayerNetworkController.All.Find(other => other.IsPlayedHere());
        return player == null ? null : player.GetCardController();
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
        if (gate != null) Show(gate, !Keyboard.current.shiftKey.isPressed);
    }
}
