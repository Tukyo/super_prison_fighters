using UnityEngine;

[System.Serializable]
public struct LegPose
{
    public float thigh; // Degrees from straight down, positive is forward
    public float knee; // Degrees the shin folds back from the thigh
}

[CreateAssetMenu(fileName = "PlayerPoseConfig", menuName = "Scriptable Objects/Entity/Player/PlayerPoseConfig")]
public class PlayerPoseConfig : ScriptableObject
{
    [Header("Running")]
    public int runCycleLength = 84; // Pixels covered by two steps
    public float thighSwing = 36f; // Degrees each way
    public float thighForward = 8f; // Keeps the swing ahead of the body
    public float stanceKnee = 14f;
    public float swingKnee = 80f; // Added while the leg comes forward
    public float leanPerSpeed = 0.9f; // Degrees forward for each unit per second

    [Header("In The Air")]
    public LegPose jumpFront = new() { thigh = 62f, knee = 78f };
    public LegPose jumpBack = new() { thigh = -14f, knee = 34f };
    public LegPose fallFront = new() { thigh = 34f, knee = 46f };
    public LegPose fallBack = new() { thigh = -20f, knee = 26f };

    [Header("Wall Sliding, Facing The Wall")]
    public LegPose wallFront = new() { thigh = 72f, knee = 96f };
    public LegPose wallBack = new() { thigh = 12f, knee = 34f };

    [Header("Wall Sliding, Facing Away")]
    public LegPose wallAwayFront = new() { thigh = 26f, knee = 40f };
    public LegPose wallAwayBack = new() { thigh = 10f, knee = 88f };

    [Header("Feel")]
    public float blendSpeed = 18f; // How fast one pose turns into the next; higher is faster
    [Range(0f, 1f)] public float footFollow = 0.5f; // How much the foot tilts with the shin
    [Range(0f, 90f)] public float headInFrontAngle = 55f; // Aiming up more than this puts the arms behind the head
}
