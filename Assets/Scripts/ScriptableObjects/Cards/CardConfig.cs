using UnityEngine;

/// <summary>
/// Dealing cards to whoever lost a round, what each special card can be tuned with, and how they land on the board.
/// </summary>
[CreateAssetMenu(fileName = "CardConfig", menuName = "Scriptable Objects/Cards/CardConfig")]
public class CardConfig : ScriptableObject
{
    [Header("Dealing")]
    [Range(1, 3)] public int count = 3;
    public float[] odds = { 40f, 25f, 17f, 10f, 6f, 2f }; // By CardRarity, compared to each other
    public FloatRange botPickTime = new(3.5f, 6.5f); // Seconds after dealing

    [Header("Cards")]
    // Only those that need more than what is on their CardData
    public AcidBloodSettings acidBlood = new();
    public AdamantiumSettings adamantium = new();
    public AdrenalineSettings adrenaline = new();
    public BloodBulletsSettings bloodBullets = new();
    public BloodMoonSettings bloodMoon = new();
    public BoneBombSettings boneBomb = new();
    public BoomerangSettings boomerang = new();
    public CannibalSettings cannibal = new();
    public ContrabandSettings contraband = new();
    public CrowdFavoriteSettings crowdFavorite = new();
    public DeathRowSettings deathRow = new();
    public InsideManSettings insideMan = new();
    public LaserSightSettings laserSight = new();
    public LeakySettings leaky = new();
    public NotGuiltySettings notGuilty = new();
    public RazorDashSettings razorDash = new();
    public SecondWindSettings secondWind = new();
    public ShrapnelSettings shrapnel = new();
    public SnitchSettings snitch = new();
    public SplintersSettings splinters = new();
    public VampireSettings vampire = new();

    [Header("Shared By Cards")]
    public BoneShardSettings boneShards = new(); // For Bone Bomb, Contagious and Splinters

    [Header("On The Board")]
    public int spacing = 146; // Pixels from one card's middle to the next
    public int height = 3; // Pixels above the middle of the screen
    public float mostRoll = 1.6f; // Degrees they land crooked

    [Header("Thrown")]
    public float throwTime = 0.34f;
    public float throwPause = 0.16f; // Until the next one
    public float throwRoll = 220f; // Degrees it turns on its way
    public float throwSize = 1.5f; // How much bigger it starts, because it comes from in front of the board
    public int throwDust = 12;

    [Header("Choosing")]
    public float mostTilt = 1f; // Toward the mouse or the stick
    public float tiltSpeed = 12f;
    public int liftHeight = 6; // Pixels the one you point at comes up
    public float chooseTime = 0.45f; // Until the chosen one lies in the middle and the others are gone

    [Header("Sounds")]
    public SoundID throwSound = SoundID.None;
    public SoundID landSound = SoundID.None;
    public SoundID pointSound = SoundID.None;
    public SoundID chooseSound = SoundID.None;
    public SoundID leaveSound = SoundID.None; // For each card that goes off the screen

    [Header("Moving Sound")]
    public SoundID moveSound = SoundID.None; // A loop, as loud as the cards move fast
    [Min(0.1f)] public float fullMoveSpeed = 6f; // Where it's loudest. 1 is from flat to fully tilted in a second
    [Min(0.1f)] public float moveSoundSpeed = 12f; // How quickly it follows. Lower is smoother
    public FloatRange movePitch = new(0.95f, 1.08f); // From slow to fast
}
