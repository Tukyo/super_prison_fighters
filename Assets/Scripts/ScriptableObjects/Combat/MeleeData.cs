using UnityEngine;

public enum MeleeLimb
{
    Hands,
    Legs
}

/// <summary>
/// An attack that stays on the player instead of flying away: a punch, a kick, or a swing with something in his hands.
/// </summary>
[CreateAssetMenu(fileName = "MeleeData", menuName = "Scriptable Objects/Combat/MeleeData")]
public class MeleeData : ScriptableObject
{
    [Header("Parts")]
    public AttackData attack;
    public MeleeLookData look;
    public bool isPunch; // With his fists, also with something on them

    [Header("Swing")]
    public MeleeLimb limb; // Takes turns with the ones he still has
    public int reach = 24; // Pixels from the shoulder, or from the hip for a leg
    [Range(0f, 90f)] public float maxAngle = 90f; // How far up or down it can go
    [Range(0f, 45f)] public float fan; // Degrees above and below the aim that a swing also hits. The aim itself comes first
    [Range(0.1f, 1f)] public float oneLimbSpeed = 1f; // How fast it still goes with only one left

    [Header("Timing")]
    // Seconds since it started
    public float windupEnd = 0.08f;
    public float strikeStart = 0.14f; // From here on it hits
    public float strikeEnd = 0.22f;
    public float duration = 0.32f; // The next one can start
    public float bufferTime = 0.1f; // A press this much too early still counts

    [Header("Sprint Attack")]
    public SprintAttackData sprintAttack; // Instead of this one, when he starts it out of a sprint

    [Header("Off A Wall")]
    public bool isKickingOff; // Turns his speed around when it hits a wall
    public float wallBoost = 3f; // Speed that comes on top
    public float wallLift = 8f; // Upward speed he gets at least

    public bool IsStriking(float time) { return time >= strikeStart && time < strikeEnd; }

    // A little further off with each tick: straight, up, down, further up, further down
    public Vector2 GetStrikeWay(Vector2 aim, float time)
    {
        const int steps = 5;
        int step = Mathf.Min(Mathf.FloorToInt((time - strikeStart) / Time.fixedDeltaTime + 0.01f), steps - 1);
        float side = step % 2 == 1 ? 1f : -1f;
        return Quaternion.Euler(0f, 0f, side * ((step + 1) / 2) * fan / 2f) * LimitAim(aim);
    }

    // Where it goes for an aim that is too steep
    public Vector2 LimitAim(Vector2 aim)
    {
        float angle = GetAngle(aim) * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(angle) * (aim.x < 0f ? -1f : 1f), Mathf.Sin(angle));
    }

    // Degrees above straight ahead
    public float GetAngle(Vector2 aim) { return Mathf.Clamp(Mathf.Atan2(aim.y, Mathf.Abs(aim.x)) * Mathf.Rad2Deg, -maxAngle, maxAngle); }
}
