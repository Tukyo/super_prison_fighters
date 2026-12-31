using UnityEngine;

// The active side is the one that hits, so one drawing works for both
[System.Serializable]
public struct MeleePose
{
    public float lean; // Degrees forward
    public LegPose activeLeg; // For a punch this is always the front leg
    public LegPose otherLeg;
    public ArmPose activeArm;
    public ArmPose otherArm;
    public int activeShift; // Pixels the shoulder goes forward
    public int otherShift;
}

[CreateAssetMenu(fileName = "MeleeLookData", menuName = "Scriptable Objects/Combat/MeleeLookData")]
public class MeleeLookData : ScriptableObject
{
    public MeleePose windup;
    public MeleePose strike; // Straight ahead. The limb that hits follows the aim by itself
    public MeleePose strikeUp;
    public MeleePose strikeDown;
    public float upAngle = 55f; // Degrees at which it looks like that
    public float downAngle = 45f;
    public LegPose otherLegInAir; // Only for kicks

    [Header("What He Holds")]
    // Degrees between his forearm and the weapon
    public float windupAngle = 60f;
    public float strikeAngle = 5f;

    public float impactStrength = 0.7f; // How many pieces it knocks off a wall, and how hard

    [Header("Sound")]
    public SoundID swingSound = SoundID.None; // Its loudest part should come when it hits
    public float swingSoundDelay; // Seconds after the press, for slow swings

    public MeleePose GetStrike(float angle)
    {
        return angle >= 0f ? Blend(strike, strikeUp, angle / upAngle) : Blend(strike, strikeDown, -angle / downAngle);
    }

    public static MeleePose Blend(MeleePose from, MeleePose to, float amount)
    {
        return new MeleePose
        {
            lean = Mathf.Lerp(from.lean, to.lean, amount),
            activeLeg = LegPose.Blend(from.activeLeg, to.activeLeg, amount),
            otherLeg = LegPose.Blend(from.otherLeg, to.otherLeg, amount),
            activeArm = ArmPose.Blend(from.activeArm, to.activeArm, amount),
            otherArm = ArmPose.Blend(from.otherArm, to.otherArm, amount),
            activeShift = Mathf.RoundToInt(Mathf.Lerp(from.activeShift, to.activeShift, amount)),
            otherShift = Mathf.RoundToInt(Mathf.Lerp(from.otherShift, to.otherShift, amount))
        };
    }
}
