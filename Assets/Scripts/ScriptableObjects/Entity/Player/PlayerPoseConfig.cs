using UnityEngine;

[System.Serializable]
public struct LegPose
{
    public float thigh; // Degrees from straight down, positive is forward
    public float knee; // Degrees the shin folds back from the thigh

    public static LegPose Blend(LegPose from, LegPose to, float amount)
    {
        return new LegPose { thigh = Mathf.LerpUnclamped(from.thigh, to.thigh, amount), knee = Mathf.LerpUnclamped(from.knee, to.knee, amount) };
    }
}

[System.Serializable]
public struct ArmPose
{
    public float upperArm; // Degrees from straight down, positive is forward
    public float elbow; // Degrees the forearm folds up from the upper arm

    public static ArmPose Blend(ArmPose from, ArmPose to, float amount)
    {
        return new ArmPose { upperArm = Mathf.LerpUnclamped(from.upperArm, to.upperArm, amount), elbow = Mathf.LerpUnclamped(from.elbow, to.elbow, amount) };
    }
}

// Everything at once, to lay over another pose
[System.Serializable]
public struct BodyPose
{
    public float lean; // Degrees forward
    public LegPose frontLeg;
    public LegPose backLeg;
    public ArmPose frontArm;
    public ArmPose backArm;
    public int frontShift; // Pixels a shoulder goes forward
    public int backShift;
    public int headShift; // Pixels forward

    public static BodyPose Blend(BodyPose from, BodyPose to, float amount)
    {
        return new BodyPose
        {
            lean = Mathf.LerpUnclamped(from.lean, to.lean, amount),
            frontLeg = LegPose.Blend(from.frontLeg, to.frontLeg, amount),
            backLeg = LegPose.Blend(from.backLeg, to.backLeg, amount),
            frontArm = ArmPose.Blend(from.frontArm, to.frontArm, amount),
            backArm = ArmPose.Blend(from.backArm, to.backArm, amount),
            frontShift = Mathf.RoundToInt(Mathf.Lerp(from.frontShift, to.frontShift, amount)),
            backShift = Mathf.RoundToInt(Mathf.Lerp(from.backShift, to.backShift, amount)),
            headShift = Mathf.RoundToInt(Mathf.Lerp(from.headShift, to.headShift, amount))
        };
    }
}

// What a wall does to it
public enum SwingState
{
    None,
    Sliding, // Goes on along the wall
    Stopping // Stays where it hit
}

// How much of a pose shows, from 0 to 1 for each part
public struct PoseLayer
{
    public BodyPose pose;
    public float body; // Lean and head
    public float arms;
    public float frontLeg;
    public float backLeg;
    public float frontHandTurn; // Degrees
    public float backHandTurn;
    public float frontSole; // 1 keeps the sole square to the shin, for a kick
    public float backSole;
    public bool isMovingItem; // What he holds in his fist, too
    public float itemAngle; // Degrees between his forearm and the item
    public float turn; // Degrees his whole body turns back
    public int sink; // Pixels lower, when he's turned and on the ground
    public bool isTurnedAround; // Faces the other way for a moment
    public SwingState swing; // Of what he holds
}

[CreateAssetMenu(fileName = "PlayerPoseConfig", menuName = "Scriptable Objects/Entity/Player/PlayerPoseConfig")]
public class PlayerPoseConfig : ScriptableObject
{
    [Header("Breathing")]
    public int restedBreathDepth = 1; // Pixels the upper body sinks when breathing out
    public int spentBreathDepth = 2;
    [Range(0f, 1f)] public float headDelay = 0.12f; // Part of a breath the head follows behind the chest

    [Header("Running")]
    public int runCycleLength = 84; // Pixels covered by two steps
    public float thighSwing = 36f; // Degrees each way
    public float thighForward = 8f; // Keeps the swing ahead of the body
    public float stanceKnee = 14f;
    public float swingKnee = 80f; // Added while the leg comes forward
    public int jogCycleLength = 72; // The same three, while jogging
    public float jogThighSwing = 28f;
    public float jogSwingKnee = 62f;
    [Range(0f, 1f)] public float hopStride = 0.4f; // Part of the stride left on one leg
    public float leanPerSpeed = 0.9f; // Degrees forward for each unit per second

    [Header("Crouching")]
    public LegPose crouchFront = new() { thigh = 98f, knee = 140f };
    public LegPose crouchBack = new() { thigh = 76f, knee = 146f };
    public float crouchLean = 14f; // Degrees forward
    public int crouchHeadDuck = 2; // Pixels the head sinks into the shoulders
    public int crouchCycleLength = 40; // Pixels covered by two steps
    public float crouchSwing = 18f; // Degrees each way

    [Header("Sliding")]
    public LegPose slideFront = new() { thigh = 82f, knee = 6f };
    public LegPose slideBack = new() { thigh = 92f, knee = 150f };
    public float slideLean = -24f; // Leaning back

    [Header("Sliding Backward")]
    public LegPose slideBackwardFront = new() { thigh = 96f, knee = 150f };
    public LegPose slideBackwardBack = new() { thigh = -74f, knee = 6f };
    public float slideBackwardLean = 24f;

    [Header("In The Air")]
    public LegPose jumpFront = new() { thigh = -4f, knee = 4f }; // Stretched out, pushing off
    public LegPose jumpBack = new() { thigh = -14f, knee = 10f };
    public LegPose topFront = new() { thigh = 100f, knee = 112f }; // Where the jump turns into a fall
    public LegPose topBack = new() { thigh = 84f, knee = 98f };
    public LegPose fallFront = new() { thigh = 98f, knee = 98f }; // Sitting: knees up in front, shins hanging
    public LegPose fallBack = new() { thigh = 82f, knee = 84f };
    public float fullPoseSpeed = 14f; // Vertical speed where the jump or fall pose is fully reached
    public float topLean = 6f; // Degrees he curls forward at the top
    public float fallLean = 0f;
    public float airLeanPerSpeed = 0.6f; // Degrees forward for each unit per second
    public float fallFlutter = 3f; // Degrees the legs kick while falling fast
    public float fallFlutterRate = 3.5f; // Kicks per second

    [Header("Landing")]
    public LegPose landFront = new() { thigh = 58f, knee = 88f };
    public LegPose landBack = new() { thigh = 22f, knee = 78f };
    public float hardLandingSpeed = 24f; // Fall speed that bends the knees all the way
    public float landRecoverSpeed = 9f; // Higher stands up sooner

    [Header("Wall Sliding, Facing The Wall")]
    public LegPose wallFront = new() { thigh = 72f, knee = 96f };
    public LegPose wallBack = new() { thigh = 12f, knee = 34f };

    [Header("Wall Sliding, Facing Away")]
    public LegPose wallAwayFront = new() { thigh = 26f, knee = 40f };
    public LegPose wallAwayBack = new() { thigh = 10f, knee = 88f };

    [Header("Wall Sliding")]
    public float wallLean = -7f; // Degrees, away from the wall when facing it
    public float wallAwayLean = -6f; // Back against it
    public float wallSway = 9f; // Degrees the legs work against the wall
    public float wallSwayRate = 2.2f; // Times per second
    public int braceHeight = 7; // Pixels above the shoulder a free hand holds the wall, when facing it
    public int braceAwayHeight = 1; // The same, reaching behind him
    public int braceSlip = 2; // Pixels the hand slips up and down

    [Header("Ledge")]
    public LegPose hangFront = new() { thigh = 14f, knee = 26f };
    public LegPose hangBack = new() { thigh = -4f, knee = 20f };
    public float hangAwayLean = -9f; // Leaning back toward the ledge when facing away from it
    public float hangSway = 6f; // Degrees his legs swing while hanging
    public float hangSwayRate = 0.6f; // Swings per second
    public LegPose climbFront = new() { thigh = 112f, knee = 128f }; // Knee coming up onto the ledge
    public LegPose climbBack = new() { thigh = -12f, knee = 14f }; // Pushing off
    public float climbLean = 20f;

    [Header("Empty Hands")]
    public ArmPose restFrontArm = new() { upperArm = -4f, elbow = 14f };
    public ArmPose restBackArm = new() { upperArm = 8f, elbow = 14f };
    public ArmPose airFrontArm = new() { upperArm = -30f, elbow = 55f };
    public ArmPose airBackArm = new() { upperArm = 42f, elbow = 40f };
    public float armSwing = 42f; // Degrees each way, opposite to the legs
    public float runElbow = 80f;
    [Range(0f, 1f)] public float twoHandedSwing = 0.35f; // Part of that with something heavy in both hands

    [Header("Sprinting Like A Ninja")]
    public ArmPose trailFrontArm = new() { upperArm = -96f, elbow = 4f };
    public ArmPose trailBackArm = new() { upperArm = -84f, elbow = 4f };
    public float trailLean = 24f; // Degrees further forward than he already leans
    public float trailAngle = -8f; // Degrees between his forearm and the weapon

    [Header("Feel")]
    public float blendSpeed = 18f; // How fast one pose turns into the next; higher is faster
    [Range(0f, 1f)] public float footFollow = 0.5f; // How much the foot tilts with the shin
    [Range(0f, 180f)] public float headInFrontAngle = 180f; // Aiming up more than this puts his arms and gun behind his head. 180 for never, because they are on the shoulder closest to you

    [Header("Fists Up")]
    public float guardTime = 0.8f; // Seconds after a punch
    public BodyPose guard = new()
    {
        lean = 6f,
        frontLeg = new LegPose { thigh = 32f, knee = 38f },
        backLeg = new LegPose { thigh = -16f, knee = 16f },
        frontArm = new ArmPose { upperArm = 22f, elbow = 112f },
        backArm = new ArmPose { upperArm = 48f, elbow = 92f }
    };

    [Header("Dashing")]
    public float dashBlendIn = 0.035f; // Seconds
    public float dashBlendOut = 0.14f;
    public BodyPose dashForward = new()
    {
        lean = 34f,
        frontLeg = new LegPose { thigh = 82f, knee = 62f }, // A long lunge
        backLeg = new LegPose { thigh = -48f, knee = 22f },
        frontArm = new ArmPose { upperArm = -62f, elbow = 26f }, // Left behind
        backArm = new ArmPose { upperArm = -34f, elbow = 44f },
        headShift = 2
    };
    public BodyPose dashBackward = new()
    {
        lean = 16f, // Hips first, his chest follows
        frontLeg = new LegPose { thigh = 62f, knee = 12f },
        backLeg = new LegPose { thigh = -22f, knee = 58f },
        frontArm = new ArmPose { upperArm = 66f, elbow = 30f },
        backArm = new ArmPose { upperArm = 44f, elbow = 46f },
        headShift = 1
    };

    [Header("Sent Flying")]
    public float flyingTurn = 30f; // Degrees he tips over, away from the hit
    public float flyingSpin = 60f; // Degrees per second on top
    public BodyPose flying = new()
    {
        lean = 34f, // Folded around the hit
        frontLeg = new LegPose { thigh = 84f, knee = 40f },
        backLeg = new LegPose { thigh = 52f, knee = 66f },
        frontArm = new ArmPose { upperArm = 96f, elbow = 24f },
        backArm = new ArmPose { upperArm = 70f, elbow = 40f },
        headShift = 1
    };

    [Header("Getting Hit")]
    // From the front; from behind he leans the other way
    public int fullFlinchWound = 9; // Pixels across. A bullet or blade that tears less throws him back less
    public BodyPose snapBack = new()
    {
        lean = -16f,
        frontLeg = new LegPose { thigh = 12f, knee = 20f },
        backLeg = new LegPose { thigh = -26f, knee = 22f },
        frontArm = new ArmPose { upperArm = 8f, elbow = 40f },
        backArm = new ArmPose { upperArm = 34f, elbow = 36f },
        headShift = -2
    };
    public BodyPose foldOver = new()
    {
        lean = 22f,
        frontLeg = new LegPose { thigh = 44f, knee = 40f },
        backLeg = new LegPose { thigh = 2f, knee = 40f },
        frontArm = new ArmPose { upperArm = 62f, elbow = 22f },
        backArm = new ArmPose { upperArm = 78f, elbow = 14f },
        headShift = 1
    };
}
