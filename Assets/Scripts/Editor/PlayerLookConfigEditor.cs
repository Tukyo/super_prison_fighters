using UnityEditor;
using UnityEngine;

/// <summary>
/// Dresses your own prisoner, until the game has a screen for it.
/// </summary>
[CustomEditor(typeof(PlayerLookConfig))]
public class PlayerLookConfigEditor : Editor
{
    private PlayerLookConfig config;

    private void OnEnable() { config = (PlayerLookConfig)target; }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        DrawLook("Your Prisoner", "Used the next time you join, when Is Random is off.", ref config.myLook);
        DrawLook("First Prisoner", "What a new player starts with in the menu.", ref config.firstLook);
    }

    private void DrawLook(string title, string help, ref PrisonerLook edited)
    {
        GUILayout.Space(10);
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);

        bool isUnset = edited.parts == null || edited.parts.Length != PrisonerLook.SlotCount || edited.colors.Length != PrisonerLook.ColorCount;
        if (GUILayout.Button("Randomize") || isUnset)
        {
            Undo.RecordObject(config, "Randomize Prisoner");
            edited = PrisonerLook.CreateRandom(config);
            EditorUtility.SetDirty(config);
        }

        EditorGUILayout.HelpBox(help, MessageType.Info);
        EditorGUI.BeginChangeCheck();
        PrisonerLook look = new() { parts = (byte[])edited.parts.Clone(), colors = (Color32[])edited.colors.Clone() };
        for (int i = 0; i < look.parts.Length; i++) look.parts[i] = DrawSlot((LookSlot)i, look.parts[i]);
        GUILayout.Space(6);
        for (int i = 0; i < look.colors.Length; i++) look.colors[i] = EditorGUILayout.ColorField(GetName((LookColor)i) + " Color", look.colors[i]);
        if (!EditorGUI.EndChangeCheck()) return;

        Undo.RecordObject(config, "Change Prisoner");
        edited = look;
        EditorUtility.SetDirty(config);
    }

    private byte DrawSlot(LookSlot slot, byte picked)
    {
        int first = PrisonerLook.IsRequired(slot) ? 1 : 0;
        string[] names = new string[config.parts.Count(slot) + 1 - first];
        for (int i = 0; i < names.Length; i++) names[i] = i + first == 0 ? "None" : config.parts.Get(slot, i + first).label;

        return (byte)(EditorGUILayout.Popup(GetName(slot), Mathf.Clamp(picked - first, 0, names.Length - 1), names) + first);
    }

    private static string GetName(System.Enum value) { return value.ToString().Replace('_', ' '); }
}
