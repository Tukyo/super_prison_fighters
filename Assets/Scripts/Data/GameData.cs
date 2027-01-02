using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The save file: everything that stays between games. Settings aren't in it, they belong to the PC.
/// </summary>
[System.Serializable]
public class GameData
{
    public long lastUpdated;
    public ProfileData profileData = new();
    public CigaretteData cigaretteData = new();
}

/// <summary>
/// Your prisoner and name, and what he can wear.
/// </summary>
[System.Serializable]
public class ProfileData
{
    public string name = "";
    public byte[] parts; // By LookSlot. Empty until he was changed for the first time
    public Color32[] colors; // By LookColor
    public List<string> bought = new(); // Slot and number of every piece, like Hair_1, every paint, like Katana_BLADE_Gold, and everything for the cell, like Ceiling_Fan_Gold
    public List<WeaponPaintData> weaponPaints = new(); // Only the ones that aren't plain
    public List<CellThingData> cellThings = new(); // What's in the cell now
}

[System.Serializable]
public class WeaponPaintData
{
    public string weapon; // Its WeaponID by name
    public uint paint; // See WeaponPaint
}

[System.Serializable]
public class CellThingData
{
    // All by name, so the lists can change
    public string slot;
    public string item;
    public string variant;
}

/// <summary>
/// Your money.
/// </summary>
[System.Serializable]
public class CigaretteData
{
    public bool hasStarted; // False until you got the ones everyone starts with
    public int owned;
    public int putIn; // In the pot of a match that isn't over. Still there on the next start if the game crashed
}
