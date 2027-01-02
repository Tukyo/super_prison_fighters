using System;
using System.Collections.Generic;
using UnityEngine;

// What cards turn into together. Assets keep these as numbers, so new ones go at the end
public enum SynergyID
{
    Bouncing_Bomb,
    Return_To_Sender,
    Rocket_Kick,
    Aimed_Bounce,
    Bounce_Shrapnel,
    Pinball,
    Last_Ray,
    Special_Delivery,
    Acid_Ghost,
    Free_Dash,
    Blood_Rocket,
    Crust,
    Scabs,
    Acid_Gun,
    Blood_Return,
    Artery,
    Slug,
    Gathering,
    Rattle,
    Cluster,
    Drinking_Dash,
    Remote_Blade,
    Blade_Storm,
    Leech,
    Hanging_Shots,
    Metal_Fists,
    Claws,
    Wolverine,
    Cannonball,
    Real_Ghost,
    Dragged_Ray,
    Floating_Shiv,
    Skeleton,
    Terminator,
    Skewer,
    Bone_Gun,
    Real_Laser,
    Laser_Ring,
    Bent_Laser,
    Donut,
    Bouncing_Laser,
    Handheld_Ray,
    Blood_Bag,
    Body_Double,
    Plague,
    Bone_Swarm,
    Reassembly,
    Circling_Pieces,
    Chain_Reaction
}

[Serializable]
public class SynergyRecipe
{
    public SynergyID id;
    public CardID[] cards; // He needs all of them. One is enough when the other half is a weapon, like a rocket
}

[Serializable]
public class BouncingBombSettings
{
    public ExplosionID explosion = ExplosionID.Rocket_Bounce; // At each wall. The big one comes at the end
}

[Serializable]
public class ReturnToSenderSettings
{
    public float delay = 0.4f; // Seconds until it turns around
    public float brake = 220f; // Speed it loses per second before that
    public float turningSpeed = 5f; // Units per second while it turns around. Slower makes it tighter
    public float turnSpeed = 720f; // Degrees per second
    public float time = 3f; // Seconds until it gives up and flies straight on
    public float catchReach = 0.9f; // Units
}

[Serializable]
public class RocketKickSettings
{
    public int reach = 70; // Pixels around him. It's fast, so this is more than for things on the floor
}

[Serializable]
public class BounceShrapnelSettings
{
    [Min(1)] public int pieces = 1; // At each wall, for each copy of Shrapnel. How many come at the end is on its CardData
}

[Serializable]
public class SpecialDeliverySettings
{
    public WeaponID[] weapons = { WeaponID.RPG, WeaponID.Minigun };
}

[Serializable]
public class AcidGhostSettings
{
    public int dropSize = 6; // Pixels of acid each tick, on whoever runs through the trail. Without this combo it's 2
}

[Serializable]
public class BloodRocketSettings
{
    [Range(0f, 1f)] public float healthShare = 0.2f; // Of a full body. It can kill him
    public float loadTime = 0.5f; // Seconds the empty tube drinks before it fires
    public int size = 8; // Pixels from its middle to its edge
    public float speed = 10.4f; // Units per second
    [Range(0f, 1f)] public float fallShare = 0.43f; // How much of gravity it feels
    [Range(0f, 1f)] public float dripChance = 0.8f; // Each tick. There are 50 in a second

    [Header("Wave")]
    public ExplosionID explosion = ExplosionID.Blood_Rocket; // How it throws and wounds people. It has no fire
    public float pushDelay = 0.1f; // Seconds, so the wave gets to people before they fly off
    public int pixels = 3000; // Of blood. All of it lands somewhere and stains that
    public int reach = 190; // Pixels to each side on a level floor
    [Range(0f, 1f)] public float bounceShare = 0.15f; // What comes off at each wall with Rubber Bullets
}

[Serializable]
public class CrustSettings
{
    public float closeTime = 1f; // Seconds until a wound hardens. Until then he bleeds like always
    public float breaks = 1.7f; // How much bigger the hole in it is than the one a hit would tear in him
    public int thickness = 3; // Pixels it can stick out past his body, after a few hits in the same place
}

[Serializable]
public class ScabSettings
{
    public AttackData needle; // One out of the rocket, and the color of all of them. A gun's hit as hard as its bullets
    public float depth = 1.5f; // Times as deep as a bullet
    public IntRange stickOut = new(5, 8); // Pixels you see of it in someone
    public int stickIn = 4;
    public IntRange crumbs = new(4, 7); // Pixels that fall off when it breaks on a wall
    public Color32 darkCrumb = new(70, 8, 14, 255);
    public Color32 lightCrumb = new(160, 30, 32, 255);

    [Header("Blood Rocket")]
    public int rocketNeedles = 90;
    public float rocketStart = 45f; // Pixels around the burst where they come out of the wave
    [Range(0f, 1f)] public float rocketLiquid = 0.4f; // What stays blood
}

[Serializable]
public class AcidGunSettings
{
    public int pixels = 90; // Of acid, where a shot ends
    public float reach = 26f; // Pixels to each side
}

[Serializable]
public class ArterySettings
{
    public int length = 20; // Pixels of blood in each strand
    public int strands = 4; // With each shot
    public float speed = 46f; // Units per second
    public float push = 3f; // Speed each shot gives whoever it hits
}

[Serializable]
public class SlugSettings
{
    [Range(0.1f, 1f)] public float speed = 0.5f; // Of a pellet's. It weighs as much as all of them
}

[Serializable]
public class GatheringSettings
{
    public float time = 0.45f; // Seconds from the shot until they strike
    public float turnSpeed = 2600f; // Degrees per second on the way to the cursor
}

[Serializable]
public class RattleSettings
{
    public int holes = 3; // More, all over inside him
    public float exitSpread = 80f; // Degrees to either side it can come out
}

[Serializable]
public class ClusterSettings
{
    public float delay = 0.25f; // Seconds until it opens
    public int parts = 4;
    public float spread = 50f; // Degrees between the outer ones
    public ExplosionID explosion = ExplosionID.Grenade;
    [Range(0f, 1f)] public float blood = 0.35f; // Of a blood rocket's wave, for each part
    public float distance = 1.1f; // Units they keep from each other

    [Header("With Spatial Targeting")]
    public float swarmSpeed = 11f; // Units per second. Slow enough to follow the cursor
    public float swarmTurn = 640f; // Degrees per second
    public float swarmTime = 4f; // Seconds until they go off by themselves
}

[Serializable]
public class DrinkingDashSettings
{
    public float volume = 260f; // Milliliters for each one he cuts
    public int drops = 150; // That float, and then get sucked into him
}

[Serializable]
public class RemoteBladeSettings
{
    public float time = 4f; // Seconds he can steer it before it comes back. When it hits anything he loses it
    public float hitPause = 0.35f; // For Blade Storm: seconds until the same weapon can cut the same one again
}

[Serializable]
public class BladeStormSettings
{
    public float time = 6f; // Seconds they circle him
    public float cooldown = 9f;
    public float radius = 1.9f; // Units
    public float turnSpeed = 330f; // Degrees per second
}

[Serializable]
public class LeechSettings
{
    public float volume = 150f; // Milliliters for each hit
    public int drops = 50; // That float, and then get sucked into him
}

[Serializable]
public class HangingShotsSettings
{
    public float distance = 1.3f; // Units from the gun, give or take
    public float spread = 0.5f;
}

[Serializable]
public class MetalFistsSettings
{
    public float reach = 1.3f; // Units around him where a punch meets a bullet. Lenient
    public float time = 0.3f; // Seconds from the start of a punch
}

[Serializable]
public class CannonballSettings
{
    public float speed = 11f; // Units per second he has to slide at
    public float gain = 1.18f; // Times his speed for everyone he hits
    public float lift = 9f;
}

[Serializable]
public class DraggedRaySettings
{
    public float speed = 6f; // Units per second it follows the cursor with
    public float time = 1.6f; // More seconds it burns
}

[Serializable]
public class FloatingShivSettings
{
    public WeaponID weapon = WeaponID.Shiv;
    public float reach = 3.2f; // Units around him
    public float pause = 0.9f; // Seconds between two stabs
}

[Serializable]
public class ClawsSettings
{
    public MeleeData melee; // Instead of his fists
    public int cutDistance = 3; // Pixels between the three cuts
}

[Serializable]
public class SkeletonSettings
{
    public float safeTime = 0.5f; // Seconds right after he burst out of his flesh
    public FloatRange burstSpeed = new(7f, 17f); // Units per second his flesh flies off with
    public int blood = 500; // Pixels that burst out with it
    [Range(0f, 1f)] public float bluntDamage = 0.34f; // To a metal one. Nothing that pierces does anything to it
    public float blastDamage = 1.1f; // The same right next to an explosion
    [Range(0f, 1f)] public float acidDamage = 0.06f;
}

[Serializable]
public class SkewerSettings
{
    public float speed = 30f; // Units per second the bullet drags him along with
    public float reach = 14f; // Units
}

[Serializable]
public class LaserSettings
{
    public Color color = new(1f, 0.12f, 0.1f);
    public float speed = 1.1f; // Times a bullet's
    public int length = 70; // Pixels
    public float wound = 0.55f; // Times the size of a bullet's hole

    [Header("Ring")]
    public int ringSize = 9; // Pixels from its middle to its edge
    public float ringSpeed = 24f; // Units per second
    public float ringDistance = 8f; // Units until it comes back

    [Header("Donut")]
    public int donutSize = 17;
    public float donutTime = 0.7f; // Seconds each bullet keeps it alive
    public float donutPause = 0.25f; // Until it can hit the same one again

    [Header("Ray")]
    public float chargeTime = 1.1f; // Seconds he has to hold the trigger. Letting go sooner does nothing
    public float rayTime = 0.5f;
    public float rayReach = 11f; // Units
    public int rayRadius = 12; // Pixels from its middle to its edge
    public int rayBullets = 4; // It takes, or what's left
}

[Serializable]
public class BentLaserSettings
{
    // The line swings like a whip: only its far end is late, never the gun
    public float pull = 260f; // How hard the end is pulled to the cursor
    public float damping = 17f; // Lower swings past it more
    [Range(0f, 1f)] public float stiffness = 0.6f; // How much of it stays straight in front of the gun
}

[Serializable]
public class BodyDoubleSettings
{
    public float time = 60f; // Seconds it follows him, and every dash starts them over
    public float lag = 0.8f; // Seconds it's behind him
    public float catchUp = 2.5f; // Times as fast, while he stands still. When it gets to him it falls to the ground
    public float standingSpeed = 1.5f; // Units per second that count as standing still
}

[Serializable]
public class PlagueSettings
{
    public int drops = 3; // Pixels of someone's poisoned blood that have to land on him
    public int holeSize = 3; // The wound that opens then, and never closes
    public int holeDepth = 2;
    public FloatRange coughTime = new(0.7f, 1.5f); // Seconds until the next one. He spits it at whoever is in front of him
    public float coughVolume = 60f; // Milliliters
}

[Serializable]
public class ChainReactionSettings
{
    // For the bones of whoever bursts
    public float more = 1.6f; // Times as many
    public float power = 1.8f; // Times the hole
    public int pierces = 2; // People each of them goes through
}

[Serializable]
public class BoneSwarmSettings
{
    public int most = 24; // Bones for one player
    public float more = 2.5f; // Times as many come out of each hit
    public float time = 9f; // Seconds, for each of them
    public float radius = 1f; // Units around the cursor
    public float speed = 17f; // Units per second at most
    public float turnSpeed = 260f; // Degrees per second
    public float power = 0.8f; // Times a normal bone's hole
}

[Serializable]
public class ReassemblySettings
{
    public int pieceSize = 8; // Pixels
    public float flyOffSpeed = 15f; // Units per second
    public float flyOffTime = 0.35f; // Seconds
    public float spread = 75f; // Degrees to either side
    public float comeBackSpeed = 24f;
    [Range(0f, 1f)] public float power = 0.35f; // Of the whole weapon's, for each piece
    public float hitPause = 0.35f; // Seconds until they can cut the same one again

    [Header("With Kinetic Brain")]
    public float circleTime = 8f; // Seconds they circle him, and one is fired with each attack
    public float radius = 1.6f; // Units
    public float turnSpeed = 300f; // Degrees per second
    public float firedSpeed = 38f;
    public float firedTime = 0.3f; // Seconds until it comes back to him
}

/// <summary>
/// Which cards make something new together, and what each of those can be tuned with. What it does is in the action it changes: shooting,
/// kicking, dying and so on.
/// </summary>
[CreateAssetMenu(fileName = "SynergyConfig", menuName = "Scriptable Objects/Cards/SynergyConfig")]
public class SynergyConfig : ScriptableObject
{
    public List<SynergyRecipe> recipes = new();

    [Header("Synergies")]
    // Only those that need a number of their own
    public BouncingBombSettings bouncingBomb = new();
    public ReturnToSenderSettings returnToSender = new();
    public RocketKickSettings rocketKick = new();
    public BounceShrapnelSettings bounceShrapnel = new();
    public SpecialDeliverySettings specialDelivery = new();
    public AcidGhostSettings acidGhost = new();
    public BloodRocketSettings bloodRocket = new();
    public CrustSettings crust = new();
    public ScabSettings scabs = new();
    public AcidGunSettings acidGun = new();
    public ArterySettings artery = new();
    public SlugSettings slug = new();
    public GatheringSettings gathering = new();
    public RattleSettings rattle = new();
    public ClusterSettings cluster = new();
    public DrinkingDashSettings drinkingDash = new();
    public RemoteBladeSettings remoteBlade = new();
    public BladeStormSettings bladeStorm = new();
    public LeechSettings leech = new();
    public HangingShotsSettings hangingShots = new();
    public MetalFistsSettings metalFists = new();
    public CannonballSettings cannonball = new();
    public DraggedRaySettings draggedRay = new();
    public FloatingShivSettings floatingShiv = new();
    public ClawsSettings claws = new();
    public SkeletonSettings skeleton = new();
    public SkewerSettings skewer = new();
    public LaserSettings laser = new();
    public BentLaserSettings bentLaser = new();
    public BodyDoubleSettings bodyDouble = new();
    public PlagueSettings plague = new();
    public ChainReactionSettings chainReaction = new();
    public BoneSwarmSettings boneSwarm = new();
    public ReassemblySettings reassembly = new();
}
