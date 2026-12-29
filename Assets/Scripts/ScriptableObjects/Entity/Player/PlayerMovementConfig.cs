using UnityEngine;

[CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "Scriptable Objects/Entity/Player/PlayerMovementConfig")]
public class PlayerMovementConfig : ScriptableObject
{
    [Header("Run")]
    public float runSpeed = 10f; // Units per second; the screen is 30 units wide
    public float groundAcceleration = 120f;
    public float groundDeceleration = 140f;
    public float airAcceleration = 85f;
    public float airDeceleration = 40f;

    [Header("Crouch")]
    public int crouchHeight = 33; // Pixels; standing is 45
    public float crouchSpeed = 4f;

    [Header("Slide")]
    [Range(0f, 1f)] public float slideStartShare = 0.9f; // Part of run speed needed for a crouch to become a slide
    public float slideFriction = 9f; // Speed lost per second, until it is down to crouch speed

    [Header("Jump")]
    public float jumpHeight = 3.5f;
    public float timeToApex = 0.32f;
    public float fallGravityMultiplier = 1.35f;
    public float releaseGravityMultiplier = 3f; // While rising with jump let go, for short hops
    public float maxFallSpeed = 24f;

    [Header("Forgiveness")]
    public float coyoteTime = 0.08f; // Seconds a jump still works after leaving the ground
    public float jumpBufferTime = 0.1f; // Seconds a jump pressed early is remembered

    [Header("Wall")]
    public float wallSlideSpeed = 4f;
    public Vector2 wallJumpSpeed = new(11f, 19f);
    public float wallJumpLockTime = 0.14f; // Seconds steering is ignored, so holding into the wall doesn't cancel the push
    public float wallCheckDistance = 0.0625f;

    [Header("Collision")]
    public LayerMask solidLayers; // Everything that blocks the body
    public LayerMask wallLayers; // What can be slid down and jumped off
    public float skinWidth = 0.03f;

    public float GetGravity() { return 2f * jumpHeight / (timeToApex * timeToApex); }
    public float GetJumpSpeed() { return 2f * jumpHeight / timeToApex; }
}
