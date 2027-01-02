using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The line of a bent laser. The gun always points straight at the cursor, and only the far end trails behind a little and springs back,
/// so the line swings like a whip. Every machine has its own.
/// </summary>
public class LaserBend
{
    private const int Pieces = 18; // Straight ones, up to its tip

    private readonly List<Vector2> points = new();
    private Vector2 tip; // Units
    private Vector2 velocity;
    private bool isReady;

    // Each tick
    public void Follow(Vector2 cursor, BentLaserSettings settings, float deltaTime)
    {
        if (!isReady) tip = cursor;
        isReady = true;
        velocity += (cursor - tip) * (settings.pull * deltaTime);
        velocity *= Mathf.Exp(-settings.damping * deltaTime);
        tip += velocity * deltaTime;
    }

    public void Forget()
    {
        isReady = false;
        velocity = Vector2.zero;
    }

    // From the gun through the tip, and straight on from there
    public List<Vector2> List(Vector2 muzzle, Vector2 aim, Vector2 cursor, float reach, BentLaserSettings settings)
    {
        points.Clear();
        points.Add(muzzle);
        Vector2 end = isReady ? tip : cursor;
        Vector2 middle = muzzle + aim * (Vector2.Distance(muzzle, cursor) * settings.stiffness);
        float length = 0f;
        for (int i = 1; i <= Pieces; i++)
        {
            float share = i / (float)Pieces;
            Vector2 next = Vector2.Lerp(Vector2.Lerp(muzzle, middle, share), Vector2.Lerp(middle, end, share), share);
            length += Vector2.Distance(points[^1], next);
            points.Add(next);
        }

        Vector2 way = end - middle;
        way = way.sqrMagnitude < 0.0001f ? aim : way.normalized;
        if (length < reach) points.Add(end + way * (reach - length));
        return points;
    }

    // Where something on the line goes next. False once it's past the tip, because from there on it flies straight
    public static bool TryFindWay(List<Vector2> line, Vector2 place, float ahead, out Vector2 way)
    {
        way = default;
        int nearest = 0;
        float nearestDistance = float.MaxValue;
        for (int i = 0; i < line.Count; i++)
        {
            float distance = (line[i] - place).sqrMagnitude;
            if (distance >= nearestDistance) continue;

            nearest = i;
            nearestDistance = distance;
        }

        if (nearest >= Pieces) return false;

        ahead += Mathf.Sqrt(nearestDistance); // Back onto it gently
        int next = nearest + 1;
        while (next < Pieces && Vector2.Distance(line[next], place) < ahead) next++;
        way = (line[next] - place).normalized;
        return way != Vector2.zero;
    }
}
