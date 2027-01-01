using UnityEngine;

/// <summary>
/// The money of the prison: what you start with, what a match costs, and what it pays.
/// </summary>
[CreateAssetMenu(fileName = "CigaretteConfig", menuName = "Scriptable Objects/Cigarettes/CigaretteConfig")]
public class CigaretteConfig : ScriptableObject
{
    [Header("You")]
    [Min(0)] public int startAmount = 20; // For a new player

    [Header("The Pot")]
    [Min(0)] public int entry = 1; // What everyone puts in at the start of a match. The prison pays for whoever is broke
    [Min(0)] public int prisonShare = 1; // What the prison adds for each player

    [Header("Packing")]
    [Min(1)] public int packSize = 20; // Cigarettes
    [Min(1)] public int cartonSize = 10; // Packs
}
