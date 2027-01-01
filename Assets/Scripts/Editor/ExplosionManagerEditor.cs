using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Sets off explosions, for whoever hosts. In play mode F12 does it where you aim.
/// </summary>
[CustomEditor(typeof(ExplosionManager))]
public class ExplosionManagerEditor : Editor
{
    private static ExplosionID chosen;
    private static bool isMine = true;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);

        ExplosionManager manager = (ExplosionManager)target;
        if (!Application.isPlaying || !manager.IsSpawned || !manager.IsServer)
        {
            EditorGUILayout.HelpBox("Host a game in Play Mode to set off explosions.", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("Explode", EditorStyles.boldLabel);
        chosen = (ExplosionID)EditorGUILayout.EnumPopup("Kind (F12)", chosen);
        isMine = EditorGUILayout.Toggle("I Get The Kills", isMine);
        if (GUILayout.Button("Where I Aim (F12)")) ExplodeAtAim();
        if (GUILayout.Button("At My Feet")) ExplodeAtFeet();
        if (GUILayout.Button("Anywhere")) Explode(LevelManager.GetRandomSpawnPoint());
    }

    #region KEYS
    [InitializeOnLoadMethod]
    private static void ListenForKeys()
    {
        InputSystem.onAfterUpdate -= ReadKeys;
        InputSystem.onAfterUpdate += ReadKeys;
    }

    private static void ReadKeys()
    {
        if (!Application.isPlaying || InputState.currentUpdateType != InputUpdateType.Dynamic || Keyboard.current == null) return;
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer || ExplosionManager.Instance == null) return;

        if (Keyboard.current.f12Key.wasPressedThisFrame) ExplodeAtAim();
    }
    #endregion

    #region ACTIONS
    private static void ExplodeAtAim()
    {
        PlayerController player = GetPlayer();
        if (player != null) Explode(player.GetAimPoint());
    }

    private static void ExplodeAtFeet()
    {
        const float feet = 20f; // Pixels below his middle

        PlayerController player = GetPlayer();
        if (player != null) Explode(player.GetMoveState().position + Vector2.down * (feet * PixelScale.UnitsPerPixel));
    }

    private static void Explode(Vector2 place)
    {
        PlayerController player = GetPlayer();
        PlayerNetworkController owner = isMine && player != null ? player.GetComponent<PlayerNetworkController>() : null;
        ExplosionManager.Instance.Explode(chosen, place, owner);
    }

    private static PlayerController GetPlayer()
    {
        NetworkObject player = NetworkManager.Singleton.LocalClient.PlayerObject;
        return player == null ? null : player.GetComponent<PlayerController>();
    }
    #endregion
}
