using UnityEngine;

/// <summary>
/// A prisoner seen from the front, wearing the same look as in a fight. For the crowd, and for looking at your own.
/// </summary>
public class PrisonerView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PixelBody pixelBody; // Set to show its front
    [SerializeField] private PlayerLookConfig config;

    // Where the joints are in the drawing, on the side to the right; pixels from the body's centre
    private static readonly Vector2 Shoulder = new(4.7f, 9.9f);
    private static readonly Vector2 Elbow = new(6.1f, 3.9f);
    private static readonly Vector2 Wrist = new(6.5f, -1.9f);
    private static readonly Vector2 Knee = new(2.4f, -10.7f);

    // Closest to you first
    private static readonly BodySegment[] Standing =
    {
        BodySegment.Hand_Front, BodySegment.Hand_Back, BodySegment.Forearm_Front, BodySegment.Forearm_Back, BodySegment.Head,
        BodySegment.Upper_Arm_Front, BodySegment.Upper_Arm_Back, BodySegment.Torso, BodySegment.Neck, BodySegment.Shin_Front,
        BodySegment.Shin_Back, BodySegment.Thigh_Front, BodySegment.Thigh_Back, BodySegment.Foot_Front, BodySegment.Foot_Back
    };
    private static readonly BodySegment[] Sitting =
    {
        BodySegment.Hand_Front, BodySegment.Hand_Back, BodySegment.Forearm_Front, BodySegment.Forearm_Back, BodySegment.Head,
        BodySegment.Shin_Front, BodySegment.Shin_Back, BodySegment.Upper_Arm_Front, BodySegment.Upper_Arm_Back, BodySegment.Torso,
        BodySegment.Neck, BodySegment.Foot_Front, BodySegment.Foot_Back
    };
    private static readonly BodySegment[] Covered =
    {
        BodySegment.Head, BodySegment.Upper_Arm_Front, BodySegment.Upper_Arm_Back, BodySegment.Torso, BodySegment.Neck
    };
    private static readonly BodySegment[] HandsOnly =
    {
        BodySegment.Hand_Front, BodySegment.Hand_Back, BodySegment.Forearm_Front, BodySegment.Forearm_Back
    };

    private PrisonerPoseData pose;
    private float phase;

    public PrisonerPoseData GetPose() { return pose; }

    public void Show(PrisonerLook look, PrisonerPoseData newPose)
    {
        phase = Random.value;
        pixelBody.Initialize(config);
        pixelBody.Dress(look);
        SetPose(newPose);
    }

    public void SetPose(PrisonerPoseData newPose)
    {
        pose = newPose;
        BodySegment[] order = pose.isCovered ? Covered : pose.drop > 0 ? Sitting : Standing;
        pixelBody.SetOrder(order, pose.areHandsInFront ? HandsOnly : null);
        Move();
    }

    void Update()
    {
        if (pose != null) Move();
    }

    private void Move()
    {
        float time = (Time.time * pose.speed + phase) * Mathf.PI * 2f;
        float bob = Mathf.Round((0.5f + 0.5f * Mathf.Sin(time)) * pose.bob);
        Vector2 body = new(0f, bob - pose.drop);

        pixelBody.SetSegment(BodySegment.Head, 0f, Vector2.zero, body);
        pixelBody.SetSegment(BodySegment.Neck, 0f, Vector2.zero, body);
        pixelBody.SetSegment(BodySegment.Torso, 0f, Vector2.zero, body);
        MoveSide(1f, body, time, BodySegment.Upper_Arm_Front, BodySegment.Forearm_Front, BodySegment.Hand_Front, BodySegment.Thigh_Front, BodySegment.Shin_Front, BodySegment.Foot_Front);
        MoveSide(-1f, body, time + 1.1f, BodySegment.Upper_Arm_Back, BodySegment.Forearm_Back, BodySegment.Hand_Back, BodySegment.Thigh_Back, BodySegment.Shin_Back, BodySegment.Foot_Back);
        pixelBody.ApplyPose();
    }

    private void MoveSide(float side, Vector2 body, float time, BodySegment upperArm, BodySegment forearm, BodySegment hand, BodySegment thigh, BodySegment shin, BodySegment foot)
    {
        Vector2 shoulder = new(Shoulder.x * side, Shoulder.y);
        Vector2 elbow = new(Elbow.x * side, Elbow.y);
        Vector2 wrist = new(Wrist.x * side, Wrist.y);
        float swing = Mathf.Sin(time) * pose.armSwing;
        float upperAngle = (pose.upperArm + swing) * side;
        float forearmAngle = (pose.forearm + swing) * side;

        Vector2 posedShoulder = shoulder + body;
        Vector2 posedElbow = posedShoulder + Turn(elbow - shoulder, upperAngle);
        pixelBody.SetSegment(upperArm, upperAngle, shoulder, posedShoulder);
        pixelBody.SetSegment(forearm, forearmAngle, elbow, posedElbow);
        pixelBody.SetSegment(hand, forearmAngle, wrist, posedElbow + Turn(wrist - elbow, forearmAngle));

        Vector2 step = new(pose.spread * side, 0f);
        Vector2 knee = new(Knee.x * side, Knee.y);
        pixelBody.SetSegment(thigh, 0f, knee, knee + step);
        pixelBody.SetSegment(shin, 0f, knee, knee + step);
        pixelBody.SetSegment(foot, 0f, knee, knee + step);
    }

    private static Vector2 Turn(Vector2 way, float degrees) { return Quaternion.Euler(0f, 0f, degrees) * way; }
}
