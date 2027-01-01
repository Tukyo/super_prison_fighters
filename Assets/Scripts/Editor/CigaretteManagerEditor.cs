using UnityEditor;
using UnityEngine;

/// <summary>
/// Your cigarettes, and buttons to get some or lose them all, to see the pile in your cell.
/// </summary>
[CustomEditor(typeof(CigaretteManager))]
public class CigaretteManagerEditor : Editor
{
    private static readonly int[] Amounts = { 1, 5, 20, 200 };

    public override bool RequiresConstantRepaint() { return Application.isPlaying; }

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter Play Mode to show editor controls.", MessageType.Info);
            return;
        }

        CigaretteManager manager = (CigaretteManager)target;
        EditorGUILayout.LabelField("Owned", manager.GetOwned().ToString());
        EditorGUILayout.LabelField("In The Pot", manager.GetPutIn().ToString());

        EditorGUILayout.BeginHorizontal();
        foreach (int amount in Amounts)
        {
            if (GUILayout.Button("+" + amount)) manager.Add(amount);
        }

        EditorGUILayout.EndHorizontal();
        if (GUILayout.Button("Lose Them All")) manager.Add(-manager.GetOwned());
        if (GUILayout.Button("Like A New Player")) manager.Add(manager.GetConfig().startAmount - manager.GetOwned());
    }
}
