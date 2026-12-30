using UnityEditor;
using UnityEngine;

/// <summary>
/// Opens any hatch right away, for whoever hosts.
/// </summary>
[CustomEditor(typeof(HatchManager))]
public class HatchManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);

        HatchManager manager = (HatchManager)target;
        if (!Application.isPlaying || !manager.IsSpawned || !manager.IsServer)
        {
            EditorGUILayout.HelpBox("Host a game in Play Mode to open hatches.", MessageType.Info);
            return;
        }

        if (GUILayout.Button("Open A Random One")) manager.OpenRandom();
        for (int i = 0; i < manager.GetHatchCount(); i++)
        {
            if (GUILayout.Button(manager.GetHatchName(i))) manager.Open(i);
        }
    }
}
