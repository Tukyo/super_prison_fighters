using System.Collections.Generic;
using UnityEngine;

// Assets keep these as numbers, so new ones go at the end
public enum CardID
{
    Double_Dash,
    Ghost,
    Double_Jump,
    Greased,
    Cardio,
    Extra_Pint,
    Fast_Clotting,
    Steel_Toes,
    Heavy_Hands,
    Impatient,
    Buckshot,
    Hollow_Points,
    Switch,
    Rubber_Bullets,
    Piercing_Bullets,
    Momentum,
    Adrenaline,
    Leaky,
    Blood_Moon,
    Contraband,
    Spatial_Targeting,
    Laser_Sight,
    Boomerang,
    Field_Goal,
    Kinetic_Brain,
    Shrapnel,
    Vampire,
    Second_Wind,
    Acid_Blood,
    Blood_Bullets,
    Blood_Skates,
    Cannibal,
    Adamantium,
    Thick_Skin,
    Bone_Bomb,
    Contagious,
    Splinters,
    Razor_Dash,
    Not_Guilty,
    Loaded_Deck,
    Warden,
    Death_Row,
    Inside_Man,
    Crowd_Favorite,
    Snitch
}

// From common to best
public enum CardRarity
{
    White,
    Green,
    Red,
    Orange,
    Purple,
    Holofoil
}

// Every number a card can change. New ones go at the end here too
public enum StatID
{
    Run_Speed,
    Ground_Grip, // How fast he stops
    Slide_Friction,
    Jump_Height,
    Air_Jumps,
    Dashes, // In a row
    Dash_Time,
    Dash_Cooldown,
    Dash_Cost,
    Stamina_Cost, // Of everything
    Blood_Volume,
    Bleed_Time,
    Punch_Power,
    Punch_Speed,
    Kick_Push,
    Kick_Speed,
    Charge_Speed, // Of sprint attacks
    Charge_Cost,
    Bullets, // For each shot
    Bullet_Spread,
    Bullet_Air_Resistance, // Not used anymore. Only the material decides
    Bullet_Wound,
    Ammo_Per_Shot,
    Fire_Interval,
    Bullet_Speed, // When it leaves the gun
    Bullet_Bounces,
    Bullet_Pierces, // Bodies it goes through
    Momentum, // How much harder he hits at a full sprint
    Adrenaline, // How much faster he is when he's nearly dead
    Homing, // Degrees per second his bullets and throws turn toward where he points
    Kick_Launch, // Speed a weapon on the floor gets from his kick, compared to a throw
    Pick_Up_Range, // Units, for what he points at
    Shards, // Out of whatever hits something
    Blood_Drinking, // Part of someone else's blood on him that heals him
    Blood_Shot_Cost, // Milliliters for each one
    Skating // How much faster he is on soaked ground
}

[System.Serializable]
public class StatChange
{
    public StatID stat;
    public float add;
    public float multiply = 1f; // After adding. More than 1 adds up with each copy: 2 is twice, three times, four times
    [Range(0f, 1f)] public float falloff = 1f; // Part of that each further copy still adds, compared to the one before it
    public bool isOnlyOnce; // Another copy of the card doesn't do it again
}

/// <summary>
/// An upgrade. It belongs to a player and changes his numbers, never the things he holds.
/// </summary>
[CreateAssetMenu(fileName = "CardData", menuName = "Scriptable Objects/Cards/CardData")]
public class CardData : ScriptableObject
{
    public CardRarity rarity;
    public bool isUnique; // Doesn't get stronger, so nobody gets it twice
    public List<StatChange> changes = new();

    [HideInInspector] public Color32[] colors; // The drawing, from Tools/Art/Cards. Half see-through means foil, see Card_Shader. A pixel is 0 when empty, otherwise 1 + its color
    [HideInInspector] public byte[] pixels; // Row by row from the bottom, as big as CardView.Size
}
