using UnityEngine;

// How he looks at one moment of a sprint attack
[System.Serializable]
public struct SprintPose
{
    public float time; // Seconds after letting go. Not used while charging
    public BodyPose pose;
    public float turn; // Degrees his whole body turns back; 90 is flat on his back
    public int sink; // Pixels he lies lower when he's turned and on the ground
    public float itemAngle; // Degrees between his forearm and what he holds
    public bool isTurnedAround; // For a spin

    // The amount can go past both ends, to swing through a pose instead of stopping at it
    public static SprintPose Blend(SprintPose from, SprintPose to, float amount)
    {
        return new SprintPose
        {
            pose = BodyPose.Blend(from.pose, to.pose, amount),
            time = Mathf.LerpUnclamped(from.time, to.time, amount),
            turn = Mathf.LerpUnclamped(from.turn, to.turn, amount),
            sink = Mathf.RoundToInt(Mathf.Lerp(from.sink, to.sink, amount)),
            itemAngle = Mathf.LerpUnclamped(from.itemAngle, to.itemAngle, amount),
            isTurnedAround = amount < 0.5f ? from.isTurnedAround : to.isTurnedAround
        };
    }
}

/// <summary>
/// The big version of an attack: held while sprinting, and let go to throw himself into it. He can't do anything else until it's over.
/// </summary>
[CreateAssetMenu(fileName = "SprintAttackData", menuName = "Scriptable Objects/Combat/SprintAttackData")]
public class SprintAttackData : ScriptableObject
{
    public AttackData attack;

    [Header("Charging")]
    public float minTime = 0.2f; // Seconds he has to hold it. Letting go sooner is just a normal attack
    public float chargeTime = 0.5f; // Seconds until it's full
    public float holdTime = 0.6f; // How much longer he can hold it, then it goes by itself
    public float chargeExertion = 0.12f; // On top of sprinting, per second
    [Range(0f, 1f)] public float releaseExertion = 0.1f;

    [Header("Strength")]
    // From the shortest charge to a full one
    public FloatRange power = new(1f, 2f); // Times the damage of the attack
    public FloatRange launchSpeed = new(8f, 18f); // How fast the other one flies
    [Range(0f, 90f)] public float launchAngle = 30f; // Degrees up
    public float launchTime = 0.5f; // Seconds he can barely steer
    public FloatRange freezeTime = new(0.05f, 0.12f); // Both stop for a blink when it hits

    [Header("Going")]
    public FloatRange lunge = new(11f, 16f); // Speed forward
    public FloatRange lift = new(0f, 0f); // And up; 0 keeps him on the ground
    public float lungeTime = 0.18f; // Seconds he keeps that speed
    public float friction = 45f; // How fast he stops after that
    public bool isPassingThrough; // Goes on after hitting someone
    public Vector2 recoil = new(2f, 0f); // Otherwise he bounces back with this

    [Header("Hitting")]
    public int reach = 34; // Pixels from his middle
    public int[] heights = { 8, 2 }; // Pixels above his middle where it hits; the first one counts most
    public float strikeStart = 0.1f; // Seconds after letting go
    public float strikeEnd = 0.25f;
    public float duration = 0.45f; // Until he can move again
    public float missTime = 0.4f; // Longer, when he hit nobody

    [Header("Looks")]
    public SprintPose charge; // Only his upper body; his legs keep running
    public SprintPose[] poses; // In order
    public SprintPose[] hitPoses; // From the moment it hits someone, if that looks different. Its last one is when he can move again
    public bool isTrailOnFeet; // The streak follows his feet, not what he holds
    public Color32 trailColor = new(255, 255, 255, 255);
    public bool isGleaming; // A glint runs down the blade while he charges, and all of it lights up when he lets go

    [Header("Sound")]
    public float swingSoundDelay; // Seconds after letting go. The sound is the one of the normal swing

    public bool IsReady(float time) { return time >= minTime; }
    public float GetCharge(float time) { return Mathf.InverseLerp(minTime, chargeTime, time); }
    public bool IsStriking(float time) { return time >= strikeStart && time < strikeEnd; }

    // Flows through all of them: a curve that bends at each one, but never stops
    public static SprintPose GetPose(SprintPose[] poses, float time)
    {
        int next = 1;
        while (next < poses.Length - 1 && time >= poses[next].time) next++;
        if (time <= poses[0].time) return poses[0];
        if (time >= poses[^1].time) return poses[^1];

        SprintPose from = poses[next - 1];
        SprintPose to = poses[next];
        SprintPose before = next > 1 ? poses[next - 2] : from;
        SprintPose after = next < poses.Length - 1 ? poses[next + 1] : to;
        if (next == 1) before.time -= 0.05f;
        if (next == poses.Length - 1) after.time += 0.05f;

        SprintPose first = Along(before, from, time);
        SprintPose middle = Along(from, to, time);
        SprintPose last = Along(to, after, time);
        SprintPose early = SprintPose.Blend(first, middle, Mathf.InverseLerp(before.time, to.time, time));
        SprintPose late = SprintPose.Blend(middle, last, Mathf.InverseLerp(from.time, after.time, time));
        return SprintPose.Blend(early, late, Mathf.InverseLerp(from.time, to.time, time));
    }

    private static SprintPose Along(SprintPose from, SprintPose to, float time) { return SprintPose.Blend(from, to, (time - from.time) / (to.time - from.time)); }

    public bool HasHitPoses() { return hitPoses != null && hitPoses.Length > 0; }

    public static float Pick(FloatRange range, float charge) { return Mathf.Lerp(range.Min, range.Max, charge); }
}
