using UnityEngine;

[CreateAssetMenu(fileName = "HealthConfig", menuName = "Scriptable Objects/Entity/HealthConfig")]
public class HealthConfig : ScriptableObject
{
    public float respawnDelay = 1.5f;
}
