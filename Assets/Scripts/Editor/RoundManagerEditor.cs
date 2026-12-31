using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;

/// <summary>
/// The score, and rounds against dummies to try them out alone, for whoever hosts.
/// </summary>
[CustomEditor(typeof(RoundManager))]
public class RoundManagerEditor : Editor
{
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
    }

    private static string GetName(ulong side)
    {
        bool isHere = NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(side, out NetworkObject fighter);
        if (!isHere) return "Someone who left";
        return fighter.IsOwnedByServer && fighter.TryGetComponent(out PlayerDummyController _) ? fighter.name + " " + side : "Player " + (fighter.OwnerClientId + 1);
    }
}
