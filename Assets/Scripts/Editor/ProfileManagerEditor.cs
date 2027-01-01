using UnityEditor;
using UnityEngine;

/// <summary>
/// A button to lose every piece you bought, to try buying them again.
/// </summary>
[CustomEditor(typeof(ProfileManager))]
public class ProfileManagerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);

        if (!Application.isPlaying)
        {
            EditorGUILayout.HelpBox("Enter Play Mode to show editor controls.", MessageType.Info);
            return;
        }

        if (GUILayout.Button("Lose Everything Bought")) ((ProfileManager)target).LoseEverythingBought();
    }
}
