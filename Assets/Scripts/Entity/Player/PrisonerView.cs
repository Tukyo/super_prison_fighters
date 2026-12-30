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
    public static readonly BodySegment[] Standing =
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

    // One arm doing something else than the pose, or on its way
    private struct Reach
    {
        public Vector2 from; // Degrees of the upper arm and the forearm, as in a pose
        public Vector2 to;
        public bool isResting; // On its way back to the pose, or there
        public float startedAt;
        public float time;
    }

    private Reach leftReach = new() { isResting = true };
    private Reach rightReach = new() { isResting = true };
    private Vector2 leftHand; // Pixels from his middle
    private Vector2 rightHand;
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

    public void SetGlow(BodySegment[] segments) { pixelBody.SetGlow(segments); }

    // Once he is shown
    public void SetLook(PrisonerLook look) { pixelBody.Dress(look); }
    public void SetLookPartly(PrisonerLook whole, PrisonerLook worn, ShownClothes clothes) { pixelBody.DressPartly(whole, worn, clothes); }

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
        Vector2 arm = GetArm(side < 0f ? leftReach : rightReach);
        float upperAngle = (arm.x + swing) * side;
        float forearmAngle = (arm.y + swing) * side;

        Vector2 posedShoulder = shoulder + body;
        Vector2 posedElbow = posedShoulder + Turn(elbow - shoulder, upperAngle);
        pixelBody.SetSegment(upperArm, upperAngle, shoulder, posedShoulder);
        pixelBody.SetSegment(forearm, forearmAngle, elbow, posedElbow);
        pixelBody.SetSegment(hand, forearmAngle, wrist, posedElbow + Turn(wrist - elbow, forearmAngle));
        Vector2 fingers = posedElbow + Turn((wrist - elbow) * 1.4f, forearmAngle);
        if (side < 0f) leftHand = fingers;
        else rightHand = fingers;

        Vector2 step = new(pose.spread * side, 0f);
        Vector2 knee = new(Knee.x * side, Knee.y);
        pixelBody.SetSegment(thigh, 0f, knee, knee + step);
        pixelBody.SetSegment(shin, 0f, knee, knee + step);
        pixelBody.SetSegment(foot, 0f, knee, knee + step);
    }

    #region HANDS
    // Left is your left. The angles are the same as in a pose
    public void MoveHand(bool isLeft, Vector2 angles, float time)
    {
        Vector2 from = GetArm(isLeft ? leftReach : rightReach);
        SetReach(isLeft, new Reach { from = from, to = angles, startedAt = Time.time, time = time });
    }

    public void RestHand(bool isLeft, float time)
    {
        Vector2 from = GetArm(isLeft ? leftReach : rightReach);
        SetReach(isLeft, new Reach { from = from, isResting = true, startedAt = Time.time, time = time });
    }

    // Pixels from the middle of the world
    public Vector2 GetHand(bool isLeft) { return (Vector2)transform.position / PixelScale.UnitsPerPixel + (isLeft ? leftHand : rightHand); }

    private void SetReach(bool isLeft, Reach reach)
    {
        if (isLeft) leftReach = reach;
        else rightReach = reach;
    }

    private Vector2 GetArm(Reach reach)
    {
        Vector2 to = reach.isResting ? new Vector2(pose.upperArm, pose.forearm) : reach.to;
        float share = reach.time > 0f ? Mathf.SmoothStep(0f, 1f, (Time.time - reach.startedAt) / reach.time) : 1f;
        return new Vector2(Mathf.LerpAngle(reach.from.x, to.x, share), Mathf.LerpAngle(reach.from.y, to.y, share));
    }
    #endregion

    private static Vector2 Turn(Vector2 way, float degrees) { return Quaternion.Euler(0f, 0f, degrees) * way; }
}
