using System;
using UnityEngine;

// What each card that does something special can be tuned with. All of them are on CardConfig. Simple changes, like one more bounce or
// more blood, are on the CardData of the card instead

[Serializable]
public class AcidBloodSettings
{
    public int drops = 8; // That have to land on someone to eat one hole
    public int holeSize = 3; // Pixels across
    public int holeDepth = 2; // Layers, and one more for each further copy
}

[Serializable]
public class AdamantiumSettings
{
    public PixelColors bones; // How they look
}

[Serializable]
public class AdrenalineSettings
{
    public float fullAtHealth = 10f; // Percent he has left when it's at its strongest
}

[Serializable]
public class BloodBulletsSettings
{
    public float cost = 115f; // Milliliters for each shot, before the CardData makes it cheaper with every copy
}

[Serializable]
public class BloodMoonSettings
{
    public float bleeding = 20f; // Milliliters a second, for each wound that would have stopped
    public int mostWounds = 5; // Only that many of them count
}

[Serializable]
public class BoneBombSettings
{
    public int bones = 20; // That can hurt someone, for each copy. Contagious uses these too
    public int holes = 7; // Torn into him on the way out
}

[Serializable]
public class BoneShardSettings
{
    public AttackHitbox prefab;
    public AttackData attack; // What one does to someone
}

[Serializable]
public class BoomerangSettings
{
    public float delay = 0.3f; // Seconds until it turns around
    public float pull = 110f; // Speed per second toward him
    public float time = 2.5f; // Seconds until it gives up and falls
    public float catchReach = 0.8f; // Units
    [Range(0f, 1f)] public float power = 0.75f; // It hits softer
}

[Serializable]
public class CannibalSettings
{
    public AttackData bite; // What tears flesh off a body
    public int biteTicks = 20; // Between two bites. There are 50 ticks in a second
    public int eatTicks = 5; // Between two loose pixels
    public int fleshVolume = 4; // Milliliters he gets for each, times his copies
}

[Serializable]
public class ContrabandSettings
{
    public WeaponID[] weapons = { WeaponID.Shiv, WeaponID.Machete, WeaponID.Katana }; // What he starts a round with, by copies
}

[Serializable]
public class CrowdFavoriteSettings
{
    public float health = 25f; // Percent he has left when someone helps him
    public float flightTime = 0.45f; // Seconds it's in the air
    public WeaponID[] weapons = { WeaponID.Shiv, WeaponID.Pipe, WeaponID.Baseball_Bat, WeaponID.Machete, WeaponID.Pistol };
}

[Serializable]
public class DeathRowSettings
{
    public float time = 5f; // Seconds he fights on, for each copy
    [Range(0f, 1f)] public float health = 0.3f; // What he gets for a kill
    public Color color = new(1f, 0.1f, 0.1f);
}

[Serializable]
public class InsideManSettings
{
    public Color32 color = new(255, 196, 64, 255);
    public int distance = 16; // Pixels in front of the hatch
}

[Serializable]
public class LaserSightSettings
{
    public Color32 lineColor = new(215, 28, 36, 255);
    public Color32 dotColor = new(255, 60, 60, 255);
    public int gap = 3; // Pixels from one speck of the line to the next
    public float flowSpeed = 24f; // Pixels per second they move along it
    public float reach = 40f; // Units
}

[Serializable]
public class LeakySettings
{
    public float hangTime = 1.5f; // Seconds until the trail falls, for each copy
    public int cost = 40; // Milliliters for each dash. How much he can lose is lethalLoss on BloodConfig
    public int drops = 12; // For each body in the trail: how many strands really land
    public int dropSize = 4; // Pixels in each of them
}

[Serializable]
public class NotGuiltySettings
{
    public int volume = 600; // Milliliters of damage that go right through him each round, for each copy
    public Color color = new(0.75f, 0.9f, 1f);
    public float time = 0.45f; // Seconds he pulses
    public FloatRange flash = new(0.3f, 0.85f); // How bright, from almost used up to all of it left
}

[Serializable]
public class RazorDashSettings
{
    public AttackData attack; // The cut
    public int reach = 16; // Pixels ahead of him
}

[Serializable]
public class SecondWindSettings
{
    public float safeTime = 0.6f; // Seconds nothing hurts him after it
}

[Serializable]
public class ShrapnelSettings
{
    public AttackData attack; // What one piece does to someone. How many there are is on the CardData
    public int mostFlying = 150; // At once, of everyone. Past that they come as fewer and bigger ones, or the game can't keep up
}

[Serializable]
public class SnitchSettings
{
    public Color32 color = new(230, 40, 44, 255);
    public int height = 44; // Pixels from the middle of the marked one up to the arrow
}

[Serializable]
public class SplintersSettings
{
    public int most = 4; // Out of one hit
}

[Serializable]
public class VampireSettings
{
    public int drinkTicks = 4; // Between two pixels off the floor. There are 50 ticks in a second
    [Range(0f, 1f)] public float floorShare = 0.4f; // Blood off the floor heals less
    [Range(0f, 1f)] public float leakyShare = 0.1f; // And the trail of a Leaky dash hardly at all
}
