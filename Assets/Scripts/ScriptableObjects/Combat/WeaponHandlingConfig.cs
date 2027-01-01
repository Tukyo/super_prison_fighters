using UnityEngine;

/// <summary>
/// Picking weapons up, dropping and throwing them, and how the ones on the floor show themselves.
/// </summary>
[CreateAssetMenu(fileName = "WeaponHandlingConfig", menuName = "Scriptable Objects/Combat/WeaponHandlingConfig")]
public class WeaponHandlingConfig : ScriptableObject
{
    [Header("Trigger")]
    public float earlyPressTime = 0.1f; // Seconds a press can come before the gun is ready and still fire it. Any earlier and it does nothing

    [Header("References")]
    public MatterConfig matter; // How everything flies

    [Header("Picking Up")]
    public int pickUpReach = 16; // Pixels around his body

    [Header("Aiming")]
    public float stickAimDistance = 8f; // Units a gamepad points ahead of him

    [Header("Throwing")]
    public int throwReach = 12; // Pixels in front of his shoulder where it leaves his hand
    public float throwSpeed = 24f; // Units per second
    public float throwLift = 2f; // Speed upward on top of that
    [Range(0f, 1f)] public float throwCarry = 0.5f; // How much of his own speed it takes along
    public float throwSpin = 1100f; // Degrees per second
    public float dangerousSpeed = 8f; // It only hurts while it's faster than this
    public FloatRange throwPower = new(0.6f, 1.5f); // It hits harder the faster it still is, compared to that speed. The least and the most
    public float bounceOff = 0.25f; // Speed it keeps after hitting someone
    public float bounceLift = 6f;
    public int stickDepth = 4; // Pixels a blade goes into him

    [Header("Dropping")]
    public float dropLift = 3f;
    public float dropSpin = 300f;

    [Header("Walls")]
    public LayerMask solidLayers;
    public int wallSpace = 7; // Pixels it stays away from a wall when he lets go right in front of one

    [Header("Sound")]
    public FloatRange dropSpeeds = new(3f, 22f); // How hard it hits the level. Softer is silent, harder is as loud as it gets
    [Range(0f, 1f)] public float quietestDrop = 0.04f;
    [Range(1f, 4f)] public float dropCurve = 2f; // Higher keeps soft drops quiet for longer, 1 is even
    public float dropPause = 0.12f; // Seconds between two of them, so it never rattles

    [Header("On The Floor")]
    public float glintInterval = 2.2f; // Seconds
    public float glintTime = 0.18f;
}
