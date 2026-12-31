using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Where someone can stand in the arena, and how to get from one place to the next.
/// </summary>
public class BotMap
{
    // The top of a block, in pixels
    public struct Floor
    {
        public float left;
        public float right;
        public float top;
    }

    // One way to another floor: from where to jump or step off, and which way
    public struct Link
    {
        public int to;
        public float from;
        public float side;
        public bool isUp;
    }

    // What a full jump and a grab at the ledge get him to
    private const float HighestJump = 140f;
    private const float WidestGap = 70f;
    private const float EdgeSpace = 12f; // Next to a platform, so he doesn't hit his head on it

    private readonly List<Floor> floors = new();
    private readonly List<List<Link>> links = new();
    private readonly Queue<int> open = new();
    private readonly Dictionary<int, Link> firstSteps = new();

    public Floor GetFloor(int index) { return floors[index]; }

    public BotMap(LayerMask standable)
    {
        foreach (Surface surface in Object.FindObjectsByType<Surface>(FindObjectsSortMode.InstanceID))
        {
            bool isPart = (standable & (1 << surface.gameObject.layer)) != 0;
            if (!isPart || !surface.TryGetComponent(out Collider2D block)) continue;

            Bounds bounds = block.bounds;
            floors.Add(new Floor { left = bounds.min.x / PixelScale.UnitsPerPixel, right = bounds.max.x / PixelScale.UnitsPerPixel, top = bounds.max.y / PixelScale.UnitsPerPixel });
        }

        for (int i = 0; i < floors.Count; i++) links.Add(FindLinks(i));
    }

    // The highest one under someone. -1 for none
    public int FindUnder(Vector2 pixel)
    {
        int found = -1;
        for (int i = 0; i < floors.Count; i++)
        {
            bool isUnder = pixel.x >= floors[i].left - 6f && pixel.x <= floors[i].right + 6f && floors[i].top <= pixel.y;
            if (isUnder && (found < 0 || floors[i].top > floors[found].top)) found = i;
        }

        return found;
    }

    private List<Link> FindLinks(int from)
    {
        List<Link> found = new();
        for (int to = 0; to < floors.Count; to++)
        {
            float height = floors[to].top - floors[from].top;
            if (to == from || height <= 0f || height > HighestJump) continue;

            if (TryFindTakeOff(floors[from], floors[to].left, -1f, out float left)) found.Add(new Link { to = to, from = left, side = 1f, isUp = true });
            if (TryFindTakeOff(floors[from], floors[to].right, 1f, out float right)) found.Add(new Link { to = to, from = right, side = -1f, isUp = true });
        }

        AddStepOff(from, floors[from].left - EdgeSpace, -1f, found);
        AddStepOff(from, floors[from].right + EdgeSpace, 1f, found);
        return found;
    }

    // Right next to that edge, on its outside
    private static bool TryFindTakeOff(Floor from, float edge, float outside, out float place)
    {
        const float inside = 8f; // Stays on his own floor

        place = Mathf.Clamp(edge + outside * EdgeSpace, from.left + inside, from.right - inside);
        float gap = (place - edge) * outside;
        return gap >= EdgeSpace - 1f && gap <= WidestGap;
    }

    private void AddStepOff(int from, float place, float side, List<Link> found)
    {
        int under = FindUnder(new Vector2(place, floors[from].top - 1f));
        if (under >= 0 && under != from) found.Add(new Link { to = under, from = place, side = side, isUp = false });
    }

    /// <summary>
    /// What to do first to get to another floor. False when he's there already, or can't get there.
    /// </summary>
    public bool TryFindWay(int from, int to, float x, out Link first)
    {
        first = default;
        if (from < 0 || to < 0 || from == to) return false;

        firstSteps.Clear();
        open.Clear();
        List<Link> nearest = new(links[from]);
        nearest.Sort((a, b) => Mathf.Abs(a.from - x).CompareTo(Mathf.Abs(b.from - x)));
        foreach (Link link in nearest)
        {
            if (firstSteps.TryAdd(link.to, link)) open.Enqueue(link.to);
        }

        while (open.Count > 0)
        {
            int next = open.Dequeue();
            if (next == to)
            {
                first = firstSteps[next];
                return true;
            }

            foreach (Link link in links[next])
            {
                if (link.to != from && firstSteps.TryAdd(link.to, firstSteps[next])) open.Enqueue(link.to);
            }
        }

        return false;
    }
}
