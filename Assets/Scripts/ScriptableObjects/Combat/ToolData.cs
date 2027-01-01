using UnityEngine;

/// <summary>
/// Something he carries on his belt and throws: how long its fuse burns, how he throws it, and what it does in the end.
/// </summary>
[CreateAssetMenu(fileName = "ToolData", menuName = "Scriptable Objects/Combat/ToolData")]
public class ToolData : ScriptableObject
{
    public ToolLookData look;
    [Range(1, 4)] public int most = 2; // He can carry this many
    public ExplosionID explosion;
    public float fuse = 2.5f; // Seconds from when the pin is out. It burns in his hand too

    [Header("Throwing")]
    public float pullTime = 0.16f; // Seconds from the press until the pin is out
    public float readyTime = 0.42f; // And until his arm is back. Letting go sooner waits for that
    public float throwTime = 0.1f; // Seconds from letting go until it leaves his hand
    public float recoverTime = 0.3f; // And from then until he can attack again
    public float throwSpeed = 18f; // Units per second
    public float throwLift = 4f; // Speed upward on top of that
}
