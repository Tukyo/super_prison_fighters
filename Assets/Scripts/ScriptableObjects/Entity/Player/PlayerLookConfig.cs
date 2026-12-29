using UnityEngine;

[CreateAssetMenu(fileName = "PlayerLookConfig", menuName = "Scriptable Objects/Entity/Player/PlayerLookConfig")]
public class PlayerLookConfig : ScriptableObject
{
    [System.Serializable]
    public struct PlayerColors
    {
        public Color body;
        public Color shade;
        public Color visor;
    }

    public PlayerColors[] players; // In the order they joined

    public PlayerColors Get(int playerIndex) { return players[playerIndex % players.Length]; }
}
