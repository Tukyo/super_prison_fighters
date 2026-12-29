using UnityEngine;

/// <summary>
/// Bends the body's joints to match what the player is doing. Only for show, so every machine works it out from the movement it sees.
/// </summary>
public class PlayerPoseController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerPoseConfig config;
    [SerializeField] private PixelBody pixelBody;

    // Where the joints are in the drawing, in pixels from the body's centre
    private static readonly Vector2 HipCenter = new(0f, -2f);
    private static readonly LegJoints FrontLeg = new(new Vector2(0.9f, -2f), new Vector2(3.6f, -10.3f), new Vector2(2.6f, -19.3f));
    private static readonly LegJoints BackLeg = new(new Vector2(-1.2f, -2f), new Vector2(-2.6f, -10.7f), new Vector2(-5.4f, -19.3f));
    private static readonly Vector2 HeelFromAnkle = new(-2.2f, -3.2f);
    private static readonly Vector2 ToeFromAnkle = new(4.7f, -3.2f);
    private const float GroundHeight = -22.5f;

    private readonly struct LegJoints
    {
        public readonly Vector2 hip;
        public readonly Vector2 knee;
        public readonly Vector2 ankle;
        public readonly float thighAngle;
        public readonly float shinAngle;

        public LegJoints(Vector2 newHip, Vector2 newKnee, Vector2 newAnkle)
        {
            hip = newHip;
            knee = newKnee;
            ankle = newAnkle;
            thighAngle = AngleFromDown(knee - hip);
            shinAngle = AngleFromDown(ankle - knee);
        }

        public LegPose GetStandingPose() { return new LegPose { thigh = thighAngle, knee = thighAngle - shinAngle }; }
    }

    private LegPose front;
    private LegPose back;
    private float lean;
    private float drop; // How far the body moves down to keep a foot on the ground
    private float runAmount; // 0 still, 1 running
    private float runPhase;
    private Vector2 shoulder;
    private Vector2 shoulderShift;

    public void Initialize(int shoulderHeight)
    {
        shoulder = new Vector2(0f, shoulderHeight);
        front = FrontLeg.GetStandingPose();
        back = BackLeg.GetStandingPose();
        lean = 0f;
        drop = 0f;
        runAmount = 0f;
        runPhase = 0f;
        shoulderShift = Vector2.zero;
    }

    // How far the pose has moved the shoulder, in units
    public Vector2 GetShoulderShift() { return shoulderShift; }

    /// <summary>
    /// wallSide is -1 for a wall on the left, 1 for the right, 0 for none.
    /// </summary>
    public void UpdatePose(PlayerMoveState move, Vector2 aim, int wallSide)
    {
        float facing = aim.x < 0f ? -1f : 1f;
        float forwardSpeed = move.velocity.x * facing;
        float blend = 1f - Mathf.Exp(-config.blendSpeed * Time.deltaTime);
        bool isRunning = move.playerState == PlayerState.Running;
        bool isGrounded = isRunning || move.playerState == PlayerState.Idle;

        PickPose(move, wallSide * facing, out LegPose targetFront, out LegPose targetBack);
        front = BlendLeg(front, targetFront, blend);
        back = BlendLeg(back, targetBack, blend);

        runAmount = Mathf.Lerp(runAmount, isRunning ? 1f : 0f, blend);
        lean = Mathf.Lerp(lean, isRunning ? forwardSpeed * config.leanPerSpeed : 0f, blend);
        if (isRunning) runPhase += forwardSpeed * Time.deltaTime / (config.runCycleLength * PixelScale.UnitsPerPixel) * Mathf.PI * 2f;

        LegPose shownFront = BlendLeg(front, GetRunPose(runPhase), runAmount);
        LegPose shownBack = BlendLeg(back, GetRunPose(runPhase + Mathf.PI), runAmount);

        float lowest = Mathf.Min(GetLowestPoint(FrontLeg, shownFront), GetLowestPoint(BackLeg, shownBack));
        drop = isGrounded ? lowest - GroundHeight : Mathf.Lerp(drop, 0f, blend);
        Vector2 bodyShift = Vector2.down * Mathf.Round(drop);

        PoseLeg(FrontLeg, shownFront, bodyShift, BodySegment.Thigh_Front, BodySegment.Shin_Front, BodySegment.Foot_Front);
        PoseLeg(BackLeg, shownBack, bodyShift, BodySegment.Thigh_Back, BodySegment.Shin_Back, BodySegment.Foot_Back);
        PoseUpperBody(aim, bodyShift, facing);

        pixelBody.SetFacing(facing);
        pixelBody.ApplyPose();
    }

    #region LEGS
    private void PickPose(PlayerMoveState move, float wallAhead, out LegPose newFront, out LegPose newBack)
    {
        newFront = FrontLeg.GetStandingPose();
        newBack = BackLeg.GetStandingPose();

        switch (move.playerState)
        {
            case PlayerState.Jumping:
                newFront = config.jumpFront;
                newBack = config.jumpBack;
                break;
            case PlayerState.Falling:
                newFront = config.fallFront;
                newBack = config.fallBack;
                break;
            case PlayerState.Wall_Sliding:
                newFront = wallAhead < 0f ? config.wallAwayFront : config.wallFront;
                newBack = wallAhead < 0f ? config.wallAwayBack : config.wallBack;
                break;
        }
    }

    private LegPose GetRunPose(float phase)
    {
        float lift = Mathf.Max(0f, Mathf.Cos(phase)); // The leg is coming forward
        return new LegPose
        {
            thigh = config.thighForward + config.thighSwing * Mathf.Sin(phase),
            knee = config.stanceKnee + config.swingKnee * lift
        };
    }

    private static LegPose BlendLeg(LegPose from, LegPose to, float amount)
    {
        return new LegPose { thigh = Mathf.Lerp(from.thigh, to.thigh, amount), knee = Mathf.Lerp(from.knee, to.knee, amount) };
    }

    private void SolveLeg(LegJoints leg, LegPose pose, out float thighTurn, out float shinTurn, out Vector2 knee, out Vector2 ankle)
    {
        thighTurn = pose.thigh - leg.thighAngle;
        shinTurn = pose.thigh - pose.knee - leg.shinAngle;
        knee = leg.hip + Turn(leg.knee - leg.hip, thighTurn);
        ankle = knee + Turn(leg.ankle - leg.knee, shinTurn);
    }

    private float GetLowestPoint(LegJoints leg, LegPose pose)
    {
        SolveLeg(leg, pose, out _, out float shinTurn, out _, out Vector2 ankle);
        float footTurn = shinTurn * config.footFollow;

        return ankle.y + Mathf.Min(Turn(HeelFromAnkle, footTurn).y, Turn(ToeFromAnkle, footTurn).y);
    }

    private void PoseLeg(LegJoints leg, LegPose pose, Vector2 shift, BodySegment thigh, BodySegment shin, BodySegment foot)
    {
        SolveLeg(leg, pose, out float thighTurn, out float shinTurn, out Vector2 knee, out Vector2 ankle);

        pixelBody.SetSegment(thigh, thighTurn, leg.hip, leg.hip + shift);
        pixelBody.SetSegment(shin, shinTurn, leg.knee, knee + shift);
        pixelBody.SetSegment(foot, shinTurn * config.footFollow, leg.ankle, ankle + shift);
    }
    #endregion

    #region UPPER BODY
    private void PoseUpperBody(Vector2 aim, Vector2 bodyShift, float facing)
    {
        // The head and arms move in whole pixels and don't lean, which would scramble the face
        Vector2 leanShift = Turn(shoulder - HipCenter, -lean) - (shoulder - HipCenter);
        Vector2 shift = bodyShift + new Vector2(Mathf.Round(leanShift.x), Mathf.Round(leanShift.y));
        float aimAngle = Mathf.Atan2(aim.y, Mathf.Abs(aim.x)) * Mathf.Rad2Deg;

        pixelBody.SetSegment(BodySegment.Torso, -lean, HipCenter, HipCenter + bodyShift);
        pixelBody.SetSegment(BodySegment.Neck, 0f, shoulder, shoulder + shift);
        pixelBody.SetSegment(BodySegment.Head, 0f, shoulder, shoulder + shift);

        for (BodySegment i = BodySegment.Hand_Front; i <= BodySegment.Weapon; i++) pixelBody.SetSegment(i, aimAngle, shoulder, shoulder + shift);
        for (BodySegment i = BodySegment.Upper_Arm_Back; i <= BodySegment.Hand_Back; i++) pixelBody.SetSegment(i, aimAngle, shoulder, shoulder + shift);

        pixelBody.SetHeadInFront(aimAngle > config.headInFrontAngle);
        shoulderShift = new Vector2(shift.x * facing, shift.y) * PixelScale.UnitsPerPixel;
    }
    #endregion

    private static float AngleFromDown(Vector2 direction) { return Mathf.Atan2(direction.x, -direction.y) * Mathf.Rad2Deg; }

    private static Vector2 Turn(Vector2 vector, float degrees) { return Quaternion.Euler(0f, 0f, degrees) * vector; }
}
