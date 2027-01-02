using UnityEditor;
using UnityEngine;

/// <summary>
/// Gives this player cards to try them out. Only for whoever hosts, in play mode.
/// </summary>
[CustomEditor(typeof(PlayerCardController))]
public class PlayerCardControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        GUILayout.Space(10);

        PlayerCardController cards = (PlayerCardController)target;
        if (!Application.isPlaying || !cards.IsSpawned || !cards.IsServer)
        {
            EditorGUILayout.HelpBox("Host a game in Play Mode to give this player cards.", MessageType.Info);
            return;
        }

        EditorGUILayout.LabelField("Give A Card", EditorStyles.boldLabel);
        foreach (CardRegistry.Entry entry in cards.GetRegistry().entries)
        {
            int count = cards.Count(entry.id);
            string label = entry.id.ToString().Replace('_', ' ') + " (" + entry.data.rarity + ")";
            if (GUILayout.Button(count == 0 ? label : label + "  x" + count)) cards.Give(entry.id);
        }

        GUILayout.Space(10);
        EditorGUILayout.LabelField("Give A Synergy", EditorStyles.boldLabel);
        foreach (SynergyRecipe recipe in cards.GetSynergies().recipes)
        {
            int count = cards.GetSynergyCount(recipe.id);
            string label = recipe.id.ToString().Replace('_', ' ') + " (" + string.Join(" + ", recipe.cards).Replace('_', ' ') + ")";
            if (!GUILayout.Button(count == 0 ? label : label + "  x" + count)) continue;

            foreach (CardID card in recipe.cards) cards.Give(card);
        }

        GUILayout.Space(10);
        if (GUILayout.Button("Take All Away")) cards.TakeAll();
        EditorGUILayout.HelpBox("Extra Pint and Fast Clotting count from the next heal or round. A new match takes all cards away.", MessageType.None);
    }
}
