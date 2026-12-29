using UnityEngine;

/// <summary>
/// How a prisoner who faces you holds himself. Both sides do the same, mirrored. Angles are degrees outward from hanging straight down.
/// </summary>
[CreateAssetMenu(fileName = "PrisonerPoseData", menuName = "Scriptable Objects/Entity/Body/PrisonerPoseData")]
public class PrisonerPoseData : ScriptableObject
{
    [Header("Arms")]
    public float upperArm = 3f;
    public float forearm = 3f; // Counted from straight down as well, not from the upper arm
    public bool areHandsInFront; // Of whatever he stands behind, like bars

    [Header("Body")]
    public int drop; // Pixels the body is lower than when standing, for sitting down
    public int spread; // Pixels each foot moves outward
    public bool isCovered; // Only his head and arms show, as under a blanket

    [Header("Moving")]
    public float speed = 1.4f; // Times per second
    public float bob = 0.5f; // Pixels
    public float armSwing = 0f; // Degrees
}
