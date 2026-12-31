using UnityEngine;

/// <summary>
/// How anything flies: bullets, shards, what someone throws, and with the same numbers the loose matter in MatterGrid. Nothing has rules
/// of its own. Only its speed and its material make a difference.
/// </summary>
public static class Flight
{
    // Gravity pulls everything down alike. The share is less than 1 only for what flies in slow motion
    public static Vector2 Fall(Vector2 velocity, MatterConfig config, float share, float time) { return velocity + Vector2.down * (config.gravity * share * time); }

    // The part of its speed left after that far. Heavy things lose less. Air has a density of 1, and blood is a lot thicker
    public static float GetSpeedLeft(MaterialData material, float density, float distance)
    {
        return Mathf.Exp(-material.airResistance / material.weight * density * distance);
    }

    /// <summary>
    /// What went into the wall comes back as far as it's bouncy. Along the wall it only loses what rubs off, and that's more the harder it
    /// hits. So skimming costs almost nothing, and head-on costs the most.
    /// </summary>
    public static Vector2 Bounce(Vector2 velocity, Vector2 normal, float bounciness, float friction)
    {
        float into = Mathf.Max(0f, -Vector2.Dot(velocity, normal));
        Vector2 along = velocity + normal * into;
        float rubbed = friction * (1f + bounciness) * into;
        return Vector2.MoveTowards(along, Vector2.zero, rubbed) + normal * (into * bounciness);
    }

    // Getting through a body takes the same energy every time, so a slow one stops in it. 0 when it doesn't get out
    public static float GetSpeedAfterBody(float speed, MaterialData material, MatterConfig config)
    {
        return Mathf.Sqrt(Mathf.Max(0f, speed * speed - config.bodyEnergy / material.weight));
    }
}
