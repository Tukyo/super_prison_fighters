using System.Collections.Generic;
using Unity.Netcode;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>
/// Opens any hatch right away and hands out any item, for whoever hosts. In play mode:
/// F6 the weapon before the one in your hands, F7 the next one.
/// </summary>
[CustomEditor(typeof(HatchManager))]
public class HatchManagerEditor : Editor
{
    private const int ButtonsPerRow = 3;

    private static bool isIntoHands = true;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);

        HatchManager manager = (HatchManager)target;
        if (!Application.isPlaying || !manager.IsSpawned || !manager.IsServer)
        {
            EditorGUILayout.HelpBox("Host a game in Play Mode to open hatches and get items.", MessageType.Info);
            return;
        }

        DrawHatchSection(manager);
        GUILayout.Space(10);
        DrawItemSection(manager);
    }

    #region INSPECTOR
    private static void DrawHatchSection(HatchManager manager)
    {
        EditorGUILayout.LabelField("Hatches", EditorStyles.boldLabel);
        EditorGUILayout.LabelField("Left In The Pool", manager.GetPoolCount().ToString());
        if (GUILayout.Button("New Pool")) manager.StartTimer();
        if (GUILayout.Button("Open A Random One")) manager.OpenRandom();
        for (int i = 0; i < manager.GetHatchCount(); i++)
        {
            if (GUILayout.Button(manager.GetHatchName(i))) manager.Open(i);
        }
    }

    private static void DrawItemSection(HatchManager manager)
    {
        EditorGUILayout.LabelField("Get An Item", EditorStyles.boldLabel);
        isIntoHands = EditorGUILayout.Toggle("Into My Hands (F6, F7)", isIntoHands);

        List<WeaponID> weapons = ListWeapons(manager, false);
        weapons.Remove(WeaponID.Fists);
        for (int i = 0; i < weapons.Count; i += ButtonsPerRow)
        {
            EditorGUILayout.BeginHorizontal();
            for (int j = i; j < Mathf.Min(i + ButtonsPerRow, weapons.Count); j++)
            {
                if (!GUILayout.Button(ObjectNames.NicifyVariableName(weapons[j].ToString()))) continue;

                if (isIntoHands) Hold(weapons[j]);
                else DropWeapon(manager, weapons[j]);
            }

            EditorGUILayout.EndHorizontal();
        }

        EditorGUILayout.BeginHorizontal();
        foreach (MagazineKind kind in System.Enum.GetValues(typeof(MagazineKind)))
        {
            if (GUILayout.Button(kind + " Magazine")) DropMagazine(manager, kind);
        }

        EditorGUILayout.EndHorizontal();
        foreach (WeaponID id in ListWeapons(manager, true))
        {
            if (GUILayout.Button(ObjectNames.NicifyVariableName(id.ToString()))) DropTool(manager, id);
        }
    }
    #endregion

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
        if (NetworkManager.Singleton == null || !NetworkManager.Singleton.IsServer) return;

        if (Keyboard.current.f6Key.wasPressedThisFrame) HoldNext(-1);
        if (Keyboard.current.f7Key.wasPressedThisFrame) HoldNext(1);
    }

    private static void HoldNext(int step)
    {
        HatchManager manager = FindAnyObjectByType<HatchManager>();
        PlayerController player = GetPlayer();
        if (manager == null || player == null) return;

        List<WeaponID> weapons = ListWeapons(manager, false);
        int current = weapons.IndexOf(player.GetMoveState().weapon.id);
        Hold(weapons[(current + step + weapons.Count) % weapons.Count]);
    }
    #endregion

    #region ACTIONS
    // What he had is gone
    public static void Hold(WeaponID id)
    {
        PlayerController player = GetPlayer();
        if (player == null || player.IsDead()) return;

        PlayerMoveState state = player.GetMoveState();
        state.weapon = state.weapon.ChangeTo(new WeaponState { id = id, isClaimed = true });
        state.melee.Stop();
        player.SetMoveState(state);
        player.GetComponent<PlayerNetworkController>().ShareWeaponStains(id, new uint[PixelBody.TotalPixels]);
    }

    private static void DropWeapon(HatchManager manager, WeaponID id)
    {
        PlayerController player = GetPlayer();
        if (player == null) return;

        DroppedWeapon prefab = (DroppedWeapon)GetReference(manager, "weaponPrefab");
        DroppedWeapon.Spawn(prefab, new WeaponState { id = id }, player.transform.position, 0f, 1f, GetToss(), 0f, new uint[PixelBody.TotalPixels]);
    }

    // He takes it by himself if he has room for it
    private static void DropMagazine(HatchManager manager, MagazineKind kind)
    {
        PlayerController player = GetPlayer();
        if (player == null) return;

        DroppedMagazine prefab = (DroppedMagazine)GetReference(manager, "magazinePrefab");
        DroppedMagazine.Spawn(prefab, kind, player.transform.position, 0f, 1f, GetToss(), 0f);
    }

    // The same
    public static void DropTool(HatchManager manager, WeaponID id)
    {
        PlayerController player = GetPlayer();
        if (player == null) return;

        DroppedTool prefab = (DroppedTool)GetReference(manager, "toolPrefab");
        DroppedTool.Spawn(prefab, new ToolItem { id = id }, player.transform.position, 0f, 1f, GetToss(), 0f, null);
    }

    private static Vector2 GetToss() { return new Vector2(Random.Range(-2f, 2f), 5f); }

    private static PlayerController GetPlayer()
    {
        NetworkObject player = NetworkManager.Singleton.LocalClient.PlayerObject;
        return player == null ? null : player.GetComponent<PlayerController>();
    }

    private static List<WeaponID> ListWeapons(HatchManager manager, bool isTools)
    {
        List<WeaponID> ids = new();
        foreach (WeaponRegistry.Entry entry in ((WeaponRegistry)GetReference(manager, "weapons")).entries)
        {
            if (entry.data.tool != null == isTools) ids.Add(entry.id);
        }

        return ids;
    }

    private static Object GetReference(HatchManager manager, string field) { return new SerializedObject(manager).FindProperty(field).objectReferenceValue; }
    #endregion
}
