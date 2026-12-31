using UnityEngine;

[CreateAssetMenu(fileName = "PlayerMovementConfig", menuName = "Scriptable Objects/Entity/Player/PlayerMovementConfig")]
public class PlayerMovementConfig : ScriptableObject
{
    [Header("Run")]
    public float jogSpeed = 7f; // Units per second; the screen is about 27 units wide
    public float sprintSpeed = 10f;
    public float groundAcceleration = 120f;
    public float groundDeceleration = 140f;
    public float airAcceleration = 85f;
    public float airDeceleration = 40f;

    [Header("Crouch")]
    public int crouchHeight = 33; // Pixels; standing is 45
    public float crouchSpeed = 4f;
    public float noLegsSpeed = 2f;

    [Header("Slide")]
    [Range(0f, 1f)] public float slideStartShare = 0.9f; // Part of sprint speed needed for a crouch to become a slide
    public float slideFriction = 9f; // Speed lost per second, until it is down to crouch speed

    [Header("Dash")]
    public float dashSpeed = 28f; // At the start. It eases into what he leaves with
    public float dashTime = 0.15f; // Seconds. Nothing can hit him meanwhile
    public float dashCooldown = 0.8f; // Seconds from the start of one dash to the next
    public float dashBufferTime = 0.15f; // Seconds a dash pressed too early is remembered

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

    [Header("Ledge")]
    public int ledgeReach = 18; // Pixels above his head he can still grab
    public int ledgeSideReach = 10; // Pixels to the side
    public int ledgeGrabHeight = 8; // Pixels above his middle; he falls until the ledge is at least this high
    public int hangHeight = 17; // Pixels from the body's centre up to the ledge while hanging
    public float hangPullSpeed = 14f; // How fast he swings into place after grabbing
    public float autoClimbDelay = 0.08f; // Seconds of holding toward the ledge, without letting go, before he climbs by himself
    public float climbTime = 0.32f; // Seconds to get on top
    public float climbExitSpeed = 6f; // Forward speed at the top when still holding
    public float ledgeCooldown = 0.25f; // Seconds before he can grab again after letting go

    [Header("Kicking Off Walls")]
    public float wallMemoryTime = 0.42f; // Seconds after running into a wall that a kick still turns that speed around
    public float excessFade = 1f; // Speed above sprinting lost per second, while he keeps steering that way in the air or sprinting

    [Header("Getting Hit")]
    public float pushFriction = 30f; // How fast a shove wears off, in speed per second
    public float flinchTime = 0.3f; // Seconds it shows

    [Header("Collision")]
    public LayerMask solidLayers; // Everything that blocks the body
    [Range(0f, 1f)] public float launchSteering = 0.2f; // How much he can still steer after a big hit sent him flying
    public float crashSpeed = 30f; // Flying into a wall this fast tears him to pieces
    public LayerMask wallLayers; // What can be slid down and jumped off
    public float skinWidth = 0.03f;

    public float GetGravity() { return 2f * jumpHeight / (timeToApex * timeToApex); }
    public float GetJumpSpeed(float height) { return Mathf.Sqrt(2f * GetGravity() * height); }
}
