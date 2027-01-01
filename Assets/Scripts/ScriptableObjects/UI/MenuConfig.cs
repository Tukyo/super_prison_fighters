using UnityEngine;

[CreateAssetMenu(fileName = "MenuConfig", menuName = "Scriptable Objects/UI/MenuConfig")]
public class MenuConfig : ScriptableObject
{
    [Header("Splash")]
    public float splashFadeTime = 0.1f; // Seconds, for the picture and the sound

    [Header("Title")]
    public float waitTime = 0.4f; // Seconds you see the wall before the plate is on its way
    public float flyTime = 0.14f; // Seconds it takes to arrive
    public float flySize = 5f; // How many times bigger it starts, because it's closer to you
    public int shakeSize = 20; // Pixels
    public float shakeTime = 0.1f; // Seconds until the shaking is about a third of that
    public float rubbleSpeed = 4f; // Units per second, on average
    public float rubbleLift = 4f; // Units per second everything also goes up
    public float bloodTime = 1.6f; // Seconds until all of the splatter is there
    public FloatRange sprayTime = new(0.05f, 0.25f); // Seconds between strands from one spot
    public FloatRange spraySpeed = new(4f, 14f); // Units per second
    public int strandsPerSpot = 7;
    public FloatRange runSpeed = new(22f, 48f); // Pixels per second blood runs down the plate
    public FloatRange dripTime = new(0.5f, 1.2f); // Seconds between drops from one line
    public int dripSize = 4; // Pixels

    public SoundID slamSound = SoundID.Title_Slam;
    public float slamHitTime = 0.14f; // Seconds into the sound that it hits
    public float slamFadeTime = 0.4f; // Seconds, when it's skipped or the wall comes down

    [Header("Collapse")]
    public SoundID collapseSound = SoundID.Title_Collapse;
    public float collapseSoundStart = 0.23f; // Seconds of it that are left out, so it cracks right away
    public float collapseTime = 1.7f; // Seconds, sets when the lamps let go and how long it rumbles
    public int collapseShake = 7; // Pixels, after the first hit
    public float breakForce = 1.6f; // Times as fast as the rubble of the hit
    public float breakSpeed = 1500f; // Pixels per second the breaking spreads from the middle
    public float darkTime = 0.7f; // Seconds of nothing, before your cell lights up

    [Header("Your Cell")]
    public float doorCloseTime = 0.44f; // Seconds the bars take to slide shut. The slam in the sound, at its pitch
    public float doorOpenTime = 1.62f; // Seconds they take to open. The last hit in the sound, at its pitch
    public float doorWalkDelay = 1f; // Seconds after they start opening that the camera goes in
    public SoundID doorOpenSound = SoundID.Gate_Open;
    public SoundID doorCloseSound = SoundID.Gate_Close;
    public float doorPitch = 1.4f; // Of both sounds. Also how much faster they play
    public float walkInTime = 0.9f; // Seconds the camera takes into the cell, and back out
    public float standUpTime = 0.4f; // Seconds he stays on his bed after you come in
    public float riseTime = 0.35f; // Seconds he takes to get up, and to sit down
    public float walkSpeed = 30f; // Pixels per second
    public float cigaretteTime = 14f; // Seconds it smokes on the floor
    public float customizeMoveTime = 0.45f; // Seconds the camera takes between views of him
    public float boardTime = 0.3f; // Seconds to pick up the board with his name
    public float relightTime = 9f; // Seconds back on his bed before he lights another

    [Header("His Sounds")]
    public SoundID stepSound = SoundID.Step_Stone_Walk;
    [Range(0f, 1f)] public float stepLoudness = 0.6f;
    [Range(0f, 1f)] public float lastStepLoudness = 0.35f; // His feet coming together when he stops
    public SoundID bodySound = SoundID.Body_Fall_Stone; // Off his bed, and back onto it
    [Range(0f, 1f)] public float getUpLoudness = 0.25f;
    [Range(0f, 1f)] public float sitDownLoudness = 0.45f;
    public float sitDownDelay = 0.12f; // Seconds from when he goes down until he touches it
}
