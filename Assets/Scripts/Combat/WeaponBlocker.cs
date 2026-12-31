using UnityEngine;

// Where he holds something: his fist, in pixels from the body's centre while he faces right, and how far it's turned from pointing up
public struct HeldPlace
{
    public Vector2 fist;
    public float turn; // Degrees

    public static HeldPlace Blend(HeldPlace from, HeldPlace to, float amount)
    {
        return new HeldPlace { fist = Vector2.Lerp(from.fist, to.fist, amount), turn = Mathf.LerpAngle(from.turn, to.turn, amount) };
    }
}

// Where a swing ran into the level
public struct WallTouch
{
    public Collider2D wall;
    public Vector2 point;
    public Vector2 normal;
    public Vector2 way; // The weapon was going
    public float share; // Of the last frame, until it touched
    public bool isPushed; // It was already against the wall
}

/// <summary>
/// Keeps what someone holds out of the level. Only for show, so every machine works it out by itself.
/// </summary>
public class WeaponBlocker
{
    private const float ClosestFist = 2f; // Pixels from his middle, when he pulls it all the way in
    private const float FistSpace = 2f; // Pixels above his fist that can be in a wall, because his hand is there
    private const int TurnStep = 4; // Degrees
    private const int SweepSteps = 16;

    private LayerMask solidLayers;
    private Rect shape; // Around the fist, pointing up
    private Vector2 center; // Of his body, in the world
    private float facing = 1f;

    public void SetLayers(LayerMask newLayers) { solidLayers = newLayers; }

    public void SetShape(RectInt bounds, Vector2 grip)
    {
        shape = Rect.MinMaxRect(bounds.xMin - grip.x, FistSpace, bounds.xMax - grip.x, Mathf.Max(FistSpace + 1f, bounds.yMax - grip.y));
    }

    public void SetBody(Vector2 newCenter, float newFacing)
    {
        center = newCenter;
        facing = newFacing;
    }

    public bool IsFree(HeldPlace place)
    {
        Vector2 middle = GetWorldPoint(place, shape.center);
        return Physics2D.OverlapBox(middle, shape.size * PixelScale.UnitsPerPixel, place.turn * facing, solidLayers) == null;
    }

    /// <summary>
    /// Pulls it in first, if there's a wall in front of it. If that isn't enough, it turns up, or down when there's no room above.
    /// </summary>
    public HeldPlace Fit(HeldPlace wanted, bool canPull)
    {
        if (IsFree(wanted)) return wanted;

        HeldPlace place = wanted;
        float side = Turn(Vector2.up, wanted.turn).x < 0f ? -1f : 1f;
        if (canPull && IsWallBeside(wanted, side))
        {
            float room = Mathf.Max(0f, side * wanted.fist.x - ClosestFist);
            for (int pull = 1; pull < room; pull++)
            {
                place.fist.x = wanted.fist.x - side * pull;
                if (IsFree(place)) return place;
            }

            place.fist.x = wanted.fist.x - side * room;
            if (IsFree(place)) return place;
        }

        float up = Mathf.DeltaAngle(0f, wanted.turn) > 0f ? -1f : 1f;
        if (TryTurn(place, up, out HeldPlace turned) || TryTurn(place, -up, out turned)) return turned;
        return wanted;
    }

    private bool TryTurn(HeldPlace place, float way, out HeldPlace turned)
    {
        turned = place;
        for (int degrees = TurnStep; degrees <= 180; degrees += TurnStep)
        {
            turned.turn = place.turn + way * degrees;
            if (!IsFree(turned)) continue;

            // No further than it has to
            for (int less = 1; less < TurnStep; less++)
            {
                HeldPlace closer = turned;
                closer.turn -= way;
                if (!IsFree(closer)) break;

                turned = closer;
            }

            return true;
        }

        return false;
    }

    private bool IsWallBeside(HeldPlace place, float side)
    {
        Vector2 tip = place.fist + Turn(Vector2.up * shape.yMax, place.turn);
        float reach = (side * tip.x + shape.width) * PixelScale.UnitsPerPixel;
        if (reach <= 0f) return false;

        Vector2 way = Vector2.right * (side * facing);
        return Physics2D.Raycast(ToWorld(new Vector2(0f, place.fist.y)), way, reach, solidLayers) || Physics2D.Raycast(ToWorld(new Vector2(0f, tip.y)), way, reach, solidLayers);
    }

    /// <summary>
    /// Goes from one place to the other and stops at the first thing in the way. True if there was something.
    /// </summary>
    public bool TryStop(HeldPlace from, HeldPlace to, out HeldPlace stopped, out WallTouch touch)
    {
        stopped = from;
        touch = default;
        for (int i = 1; i <= SweepSteps; i++)
        {
            HeldPlace next = HeldPlace.Blend(from, to, i / (float)SweepSteps);
            if (IsFree(next))
            {
                stopped = next;
                continue;
            }

            touch = FindTouch(stopped, next);
            touch.share = (i - 1f) / SweepSteps;
            return true;
        }

        return false;
    }

    // At the part of it that's closest to the wall; from the tip down, because that usually hits first
    public WallTouch FindTouch(HeldPlace clear, HeldPlace blocked)
    {
        Vector2 size = shape.size * PixelScale.UnitsPerPixel;
        Collider2D wall = Physics2D.OverlapBox(GetWorldPoint(blocked, shape.center), size, blocked.turn * facing, solidLayers);
        if (wall == null) return default;

        float nearest = float.MaxValue;
        Vector2 point = center;
        Vector2 way = Vector2.zero;
        for (float height = shape.yMax; height >= shape.yMin; height--)
        {
            for (int i = 0; i <= 2; i++)
            {
                Vector2 part = new(Mathf.Lerp(shape.xMin, shape.xMax, i * 0.5f), height);
                Vector2 place = GetWorldPoint(blocked, part);
                Vector2 closest = wall.ClosestPoint(place);
                float distance = Vector2.Distance(place, closest);
                if (distance >= nearest) continue;

                nearest = distance;
                point = closest;
                way = (place - GetWorldPoint(clear, part)).normalized;
            }
        }

        // From his body, so it's always on the outside of the wall
        const float beyond = 2f * PixelScale.UnitsPerPixel;
        Vector2 toPoint = point - center;
        RaycastHit2D hit = Physics2D.Raycast(center, toPoint, toPoint.magnitude + beyond, solidLayers);
        if (hit.collider == null) return new WallTouch { wall = wall, point = point, normal = -toPoint.normalized, way = way };
        return new WallTouch { wall = hit.collider, point = hit.point, normal = hit.normal, way = way };
    }

    // How many pixels of a gun are in a wall, from his shoulder to its tip
    public float GetOverlap(Vector2 shoulder, float angle, float length)
    {
        Vector2 way = Turn(Vector2.right, angle);
        way.x *= facing;
        RaycastHit2D wall = Physics2D.Raycast(ToWorld(shoulder), way, length * PixelScale.UnitsPerPixel, solidLayers);
        return wall.collider == null ? 0f : length - wall.distance / PixelScale.UnitsPerPixel;
    }

    private Vector2 GetWorldPoint(HeldPlace place, Vector2 part) { return ToWorld(place.fist + Turn(part, place.turn)); }
    private Vector2 ToWorld(Vector2 pixels) { return center + new Vector2(pixels.x * facing, pixels.y) * PixelScale.UnitsPerPixel; }
    private static Vector2 Turn(Vector2 vector, float degrees) { return Quaternion.Euler(0f, 0f, degrees) * vector; }
}
