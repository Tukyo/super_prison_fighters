using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// What a blast does to one body or piece: how hard it's pushed, and where it's torn. Only on the server.
/// </summary>
public class BlastWounds
{
    public readonly float share; // How much of the blast gets to the closest part of it, from 0 to 1
    public readonly Vector2 push; // Speed
    public readonly int count; // Holes

    private readonly PixelBody body;
    private readonly BlastMap map;
    private readonly ExplosionData data;
    private readonly List<ushort> numbers = new(); // Every pixel close enough to be torn
    private readonly List<Vector2Int> places = new();

    public BlastWounds(PixelBody newBody, PixelPose pose, BlastMap newMap, ExplosionData newData)
    {
        body = newBody;
        map = newMap;
        data = newData;

        List<Vector2Int> allPlaces = new();
        ushort[] all = body.FindInside(pose, map.GetArea(), allPlaces);
        int nearest = int.MaxValue;
        for (int i = 0; i < all.Length; i++)
        {
            if (!map.TryGetSteps(allPlaces[i], out int steps)) continue;

            nearest = Mathf.Min(nearest, steps);
            if (steps >= data.tearReach * BlastMap.Steps) continue;

            numbers.Add(all[i]);
            places.Add(allPlaces[i]);
        }

        if (nearest == int.MaxValue) return;

        share = 1f - nearest / (float)(map.reach * BlastMap.Steps);
        push = map.GetPush(body.transform.position, share, 1f, data); // A body weighs about as much as water
        count = Mathf.CeilToInt(data.holes * Mathf.Clamp01(1f - nearest / (float)(data.tearReach * BlastMap.Steps)));
    }

    // Mostly the side of him that faces the blast. The rest stays whole and flies off
    private int PickExposed()
    {
        const int tries = 5;

        int best = 0;
        int nearest = int.MaxValue;
        for (int i = 0; i < tries; i++)
        {
            int index = Random.Range(0, numbers.Count);
            map.TryGetSteps(places[index], out int steps);
            if (steps >= nearest) continue;

            best = index;
            nearest = steps;
        }

        return best;
    }

    /// <summary>
    /// The next hole, in what's still there. The velocity is for whatever comes off. False when nothing in its reach is left.
    /// </summary>
    public bool TryGetHole(out WoundData wound, out Vector2 velocity)
    {
        wound = default;
        velocity = Vector2.zero;
        while (numbers.Count > 0)
        {
            int index = PickExposed();
            ushort number = numbers[index];
            Vector2Int place = places[index];
            numbers[index] = numbers[^1];
            places[index] = places[^1];
            numbers.RemoveAt(numbers.Count - 1);
            places.RemoveAt(places.Count - 1);
            if (!body.IsShown(number)) continue;

            map.TryGetSteps(place, out int steps);
            float strength = 1f - steps / (float)(data.tearReach * BlastMap.Steps);
            int size = Mathf.RoundToInt(Mathf.Lerp(data.holeSize.Min, data.holeSize.Max, strength));
            int depth = Mathf.RoundToInt(Mathf.Lerp(data.holeDepth.Min, data.holeDepth.Max, strength));
            wound = WoundData.CreateHole(PixelBody.GetSegment(number), PixelBody.GetCell(number), size, depth);
            velocity = map.GetPush((Vector2)place * PixelScale.UnitsPerPixel, map.GetShare(place), 1f, data);
            return true;
        }

        return false;
    }
}
