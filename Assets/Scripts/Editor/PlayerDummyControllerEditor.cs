using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Everything for trying things out on dummies, for whoever hosts. In play mode:
/// F1 standing dummy, F2 moving, F3 fighting, F4 you can't die, F5 clear dummies, bodies, guns, blood and loose matter.
/// </summary>
[CustomEditor(typeof(PlayerDummyController))]
public class PlayerDummyControllerEditor : Editor
{
    private const string PrefabPath = "Assets/Prefabs/Entity/Prefab_Entity_Player_Dummy.prefab";

    private const double RefreshDelay = 0.25; // Redrawing every frame costs more than the whole game

    private PlayerDummyController dummy;
    private double nextRefresh;
    private int spawnCount = 1;
    private static bool canPlayerDie = true;

    private void OnEnable()
    {
        dummy = (PlayerDummyController)target;
        EditorApplication.update += Refresh;
    }

    private void OnDisable()
    {
        EditorApplication.update -= Refresh;
    }

    // Keeps the numbers moving
    private void Refresh()
    {
        if (!Application.isPlaying || EditorApplication.timeSinceStartup < nextRefresh) return;

        nextRefresh = EditorApplication.timeSinceStartup + RefreshDelay;
        Repaint();
    }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);

        if (!Application.isPlaying || !dummy.IsSpawned)
        {
            EditorGUILayout.HelpBox("Enter Play Mode to show editor controls.", MessageType.Info);
            return;
        }

        if (!dummy.IsServer)
        {
            EditorGUILayout.HelpBox("Only the host controls dummies.", MessageType.Info);
            return;
        }

        DrawDummySection();
        GUILayout.Space(10);
        DrawSpawnSection();
        GUILayout.Space(10);
        DrawWorldSection();
    }

    #region INSPECTOR
    private void DrawDummySection()
    {
        HealthController health = dummy.GetComponent<HealthController>();
        PlayerDamageController damage = dummy.GetComponent<PlayerDamageController>();

        EditorGUILayout.LabelField("This Dummy", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Health", health.GetHealth().ToString("0"));
        EditorGUILayout.LabelField("Wounds", damage.GetWoundCount().ToString());

        bool canDie = EditorGUILayout.Toggle("Can Die", health.CanDie());
        if (canDie != health.CanDie()) health.SetCanDie(canDie);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Heal")) Heal(health, damage);
        GUI.enabled = health.CanDie();
        if (GUILayout.Button("Kill")) health.Kill();
        GUI.enabled = true;
        EditorGUILayout.EndHorizontal();
    }

    private void DrawSpawnSection()
    {
        EditorGUILayout.LabelField("Spawn Dummies", EditorStyles.boldLabel);
        spawnCount = EditorGUILayout.IntSlider("How Many", spawnCount, 1, 20);

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Standing (F1)")) SpawnSeveral(DummyBehaviour.Stand);
        if (GUILayout.Button("Moving (F2)")) SpawnSeveral(DummyBehaviour.Move);
        if (GUILayout.Button("Fighting (F3)")) SpawnSeveral(DummyBehaviour.Fight);
        EditorGUILayout.EndHorizontal();
    }

    private static void DrawWorldSection()
    {
        EditorGUILayout.LabelField("World", EditorStyles.boldLabel);
        if (GUILayout.Button(canPlayerDie ? "Make Me Unkillable (F4)" : "Let Me Die Again (F4)")) TogglePlayerDeath();

        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Clear Dummies")) ClearDummies();
        if (GUILayout.Button("Clear Bodies")) ClearBodies();
        EditorGUILayout.EndHorizontal();
    }

    private void SpawnSeveral(DummyBehaviour behaviour)
    {
        for (int i = 0; i < spawnCount; i++) Spawn(behaviour, GetSpawnPoint());
    }
    #endregion

    #region KEYS
    [InitializeOnLoadMethod]
    private static void ListenForKeys()
    {
        InputSystem.onAfterUpdate -= ReadKeys;
        InputSystem.onAfterUpdate += ReadKeys;
        EditorApplication.playModeStateChanged += _ => canPlayerDie = true;
    }

    private static void ReadKeys()
    {
        if (!Application.isPlaying || InputState.currentUpdateType != InputUpdateType.Dynamic || Keyboard.current == null) return;
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

        if (Keyboard.current.f1Key.wasPressedThisFrame) Spawn(DummyBehaviour.Stand, PickPlace());
        if (Keyboard.current.f2Key.wasPressedThisFrame) Spawn(DummyBehaviour.Move, PickPlace());
        if (Keyboard.current.f3Key.wasPressedThisFrame) Spawn(DummyBehaviour.Fight, PickPlace());
        if (Keyboard.current.f4Key.wasPressedThisFrame) TogglePlayerDeath();
        if (!Keyboard.current.f5Key.wasPressedThisFrame) return;

        ClearDummies();
        ClearBodies();
    }
    #endregion

    #region ACTIONS
    private static void Heal(HealthController health, PlayerDamageController damage)
    {
        health.Refill();
        damage.Heal();
    }

    public static PlayerDummyController Spawn(DummyBehaviour behaviour, Vector2 position)
    {
        PlayerDummyController prefab = AssetDatabase.LoadAssetAtPath<PlayerDummyController>(PrefabPath);
        PlayerDummyController spawned = Instantiate(prefab, position, Quaternion.identity);
        spawned.name = $"Dummy_{behaviour}";
        spawned.SetBehaviour(behaviour);
        spawned.GetComponent<NetworkObject>().Spawn(true);
        return spawned;
    }

    private static GameObject GetPlayer() { return NetworkManager.Singleton.LocalClient.PlayerObject.gameObject; }
    private static Vector2 GetSpawnPoint() { return LevelManager.GetRandomSpawnPoint(); }

    // At the mouse, or at a spawn point when that isn't over an open spot of the level
    private static Vector2 PickPlace()
    {
        Vector2 mouse = GetPlayer().GetComponent<PlayerWeaponController>().GetMouseWorldPosition();
        Vector2 onScreen = CameraManager.Instance.GetMainCamera().WorldToViewportPoint(mouse);
        bool isInView = onScreen.x > 0f && onScreen.x < 1f && onScreen.y > 0f && onScreen.y < 1f;
        bool isOpen = Physics2D.OverlapBox(mouse, new Vector2(0.7f, 1.3f), 0f, LayerMask.GetMask("Ground", "Wall", "Ceiling")) == null;

        return isInView && isOpen ? mouse : GetSpawnPoint();
    }

    public static void TogglePlayerDeath()
    {
        canPlayerDie = !canPlayerDie;
        GetPlayer().GetComponent<HealthController>().SetCanDie(canPlayerDie);
        Debug.Log(canPlayerDie ? "You can die again" : "You can't die");
    }

    // Only the ones spawned while playing; dummies that belong to the scene stay
    public static void ClearDummies()
    {
        foreach (PlayerDummyController spawned in FindObjectsByType<PlayerDummyController>(FindObjectsSortMode.None))
        {
            if (spawned.IsSpawned && !spawned.IsPartOfScene()) spawned.NetworkObject.Despawn();
        }
    }

    public static void ClearBodies()
    {
        while (SeveredPiece.All.Count > 0) SeveredPiece.All[0].NetworkObject.Despawn();
        DroppedObject.ClearAll();
        BloodManager.Instance.Clear();
        MatterManager.Instance.Clear();
        MeltRayManager.Instance.Clear();
        ExplosionManager.Instance.Clear();
    }
    #endregion
}
