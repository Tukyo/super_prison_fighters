using UnityEngine;

[CreateAssetMenu(fileName = "ToolLookData", menuName = "Scriptable Objects/Combat/ToolLookData")]
public class ToolLookData : ScriptableObject
{
    public ItemLookData belt; // Small, on his belt. Its zones are the same as those of the real one, so it has the same paint

    [Header("What Falls Off")]
    public LoosePieceData pin; // Out of his other hand
    public LoosePieceData lever;

    [Header("Poses")]
    // The front arm has it. The other one pulls the pin and then points where he aims
    public BodyPose grip;
    public BodyPose pull;
    public BodyPose aim;
    public BodyPose whip; // Halfway through the throw
    public BodyPose release;
    public BodyPose follow;
    public float shake = 2.2f; // Degrees his arm shakes, right before it goes off

    [Header("Light")]
    // It blinks faster and faster until it goes off
    public float slowBlink = 0.55f; // Seconds from one to the next, at first
    public float fastBlink = 0.07f; // And at the end
    [Range(0f, 1f)] public float blinkShare = 0.35f; // How much of that it's on
    public int lightRadius = 16; // Pixels
    [ColorUsage(false, true)] public Color lightColor = new(0.4f, 0.07f, 0.03f);

    [Header("Sound")]
    public SoundID pinSound = SoundID.None;
    public SoundID throwSound = SoundID.None;

    public bool IsBlinking(float left, float fuse)
    {
        float passed = fuse - left;
        float slow = 1f / slowBlink;
        float fast = 1f / fastBlink;
        float blinks = slow * passed + (fast - slow) * passed * passed / (2f * fuse);
        return Mathf.Repeat(blinks, 1f) < blinkShare;
    }
}
