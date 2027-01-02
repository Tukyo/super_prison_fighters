using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The red line out of every gun someone with the Laser Sight card holds. Everyone sees it.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PlayerLaserSight : MonoBehaviour
{
    private readonly PixelMesh mesh = new();
    private bool isReady;
    private bool isEmpty;
    private Vector2 rayStart; // Pixels
    private Vector2 rayWay;
    private float rayLength;
    private float rayRadius;
    private float charge; // 0 to 1
    private readonly List<Vector2> path = new(); // Units

    public void Initialize()
    {
        if (!isReady) mesh.Create(GetComponent<MeshFilter>());
        isReady = true;
        isEmpty = false;
        Hide(null);
    }

    void OnDestroy()
    {
        if (isReady) mesh.Remove();
    }

    // What he shot before is still there
    public void Hide(PlayerNetworkController owner)
    {
        bool hasRings = owner != null && (rayLength > 0f || charge > 0f || AttackHitbox.Rings.Exists(ring => ring.IsRingOf(owner)));
        if (hasRings)
        {
            isEmpty = false;
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            mesh.Clear();
            DrawRings(owner);
            mesh.Upload();
            return;
        }

        if (isEmpty) return;

        isEmpty = true;
        mesh.Clear();
        mesh.Upload();
    }

    public void Show(LaserSightSettings settings, PlayerNetworkController owner, Vector2 muzzle, Vector2 aim, LayerMask solidLayers)
    {
        isEmpty = false;
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        mesh.Clear();

        FindPath(settings.reach, owner, muzzle, aim, solidLayers);
        float offset = Mathf.Repeat(Time.time * settings.flowSpeed, settings.gap);
        for (int i = 0; i + 1 < path.Count; i++) offset = DrawLine(path[i] / PixelScale.UnitsPerPixel, path[i + 1] / PixelScale.UnitsPerPixel, offset, settings);
        Vector2 end = path[^1]; // The path is used again for what he shot
        DrawRings(owner);
        mesh.AddBlock(Vector2Int.FloorToInt(end / PixelScale.UnitsPerPixel) - Vector2Int.one, Vector2Int.one * 2, settings.dotColor, 0f);
        mesh.Upload();
    }

    // Returns how far into the next one its first dot is
    private float DrawLine(Vector2 from, Vector2 to, float offset, LaserSightSettings settings)
    {
        float length = Vector2.Distance(from, to);
        Vector2 way = length == 0f ? Vector2.zero : (to - from) / length;
        float along = offset;
        for (; along < length; along += settings.gap) mesh.AddBlock(Vector2Int.FloorToInt(from + way * along), Vector2Int.one, settings.lineColor, 0f);
        return along - length;
    }

    // Straight, and with the Bouncing Laser synergy off the walls, just like what he shoots
    private void FindPath(float reach, PlayerNetworkController owner, Vector2 muzzle, Vector2 aim, LayerMask solidLayers)
    {
        PlayerCardController cards = owner.GetCardController();
        int bounces = cards.GetSynergyCount(SynergyID.Bouncing_Laser) > 0 ? Mathf.RoundToInt(cards.GetStat(StatID.Bullet_Bounces, 0f)) : 0;
        Vector2 place = muzzle;
        path.Clear();
        path.Add(place);
        List<Vector2> bent = owner.GetWeaponController().ListBend(muzzle, aim, reach);
        for (int i = 1; bent != null && i < bent.Count; i++)
        {
            Vector2 way = bent[i] - place;
            float whole = way.magnitude;
            if (whole < 0.001f) continue;

            aim = way / whole;
            float length = GetLength(whole, owner, place, aim, solidLayers);
            place += aim * length;
            reach -= length;
            path.Add(place);
            if (length >= whole) continue;
            if (!TryBounce(ref place, ref aim, ref bounces, solidLayers)) return;
            break; // Straight from there on
        }

        if (bent != null && path[^1] == bent[^1]) return;

        while (reach > 0f)
        {
            float length = GetLength(reach, owner, place, aim, solidLayers);
            place += aim * length;
            reach -= length;
            path.Add(place);

            if (!TryBounce(ref place, ref aim, ref bounces, solidLayers)) return;
        }
    }

    private static bool TryBounce(ref Vector2 place, ref Vector2 aim, ref int bounces, LayerMask solidLayers)
    {
        RaycastHit2D wall = Physics2D.Raycast(place - aim * 0.02f, aim, 0.06f, solidLayers);
        if (bounces == 0 || wall.collider == null) return false;

        bounces--;
        aim = Vector2.Reflect(aim, wall.normal);
        place += wall.normal * 0.03f;
        return true;
    }

    // All of it red, and brightest in the middle
    private void DrawBolt(AttackHitbox bolt, Color color)
    {
        bolt.ListPath(path);
        Color core = Color.Lerp(color, new Color(1f, 0.62f, 0.5f), 0.7f);
        foreach (Vector2 point in path)
        {
            Vector2Int pixel = Vector2Int.FloorToInt(point / PixelScale.UnitsPerPixel);
            mesh.AddBlock(pixel - Vector2Int.one, new Vector2Int(3, 3), color * 0.75f + Color.black * 0.25f, 0f);
        }

        foreach (Vector2 point in path) mesh.AddBlock(Vector2Int.FloorToInt(point / PixelScale.UnitsPerPixel), Vector2Int.one, core, 0f);
        if (path.Count > 0) LightManager.Instance.AddGlow(path[path.Count / 2], 46, color * 1.3f);
    }

    // For what comes out of the gun itself. In pixels, and no length or charge for none
    public void SetRay(Vector2 start, Vector2 way, float length, float radius, float newCharge)
    {
        rayStart = start;
        rayWay = way;
        rayLength = length;
        rayRadius = radius;
        charge = newCharge;
    }

    // The Warden's ray, lying down: white hot inside, orange outside, and it flickers
    private void DrawRay()
    {
        Vector2 across = Vector2.Perpendicular(rayWay);
        int widest = Mathf.CeilToInt(rayRadius) + 3;
        for (int i = 0; i < rayLength; i++)
        {
            float flicker = Mathf.Sin(i * 0.35f - Time.time * 60f) * 1.2f + Mathf.Sin(i * 0.13f + Time.time * 37f);
            float radius = Mathf.Min(rayRadius + flicker, 3f + i * 0.9f); // Narrow where it leaves the gun
            for (int side = -widest; side <= widest; side++)
            {
                float share = Mathf.Abs(side) / Mathf.Max(1f, radius);
                if (share > 1f) continue;

                Color32 color = share < 0.34f ? new Color32(255, 240, 214, 255) : share < 0.52f ? new Color32(255, 184, 92, 255) : share < 0.82f ? new Color32(236, 112, 28, 255) : new Color32(150, 52, 14, 255);
                mesh.AddBlock(Vector2Int.FloorToInt(rayStart + rayWay * i + across * side), Vector2Int.one * (share > 0.9f ? 1 : 2), color, 0f);
            }

            if (i % 50 == 0) LightManager.Instance.AddGlow((rayStart + rayWay * i) * PixelScale.UnitsPerPixel, 100, new Color(1.3f, 0.62f, 0.2f));
        }
    }

    // Embers fly into the barrel, and a ball of heat grows there
    private void DrawCharge()
    {
        const int embers = 22;

        for (int i = 0; i < embers; i++)
        {
            float age = Mathf.Repeat(Time.time * 2.2f + i * 0.37f, 1f);
            Vector2 away = Quaternion.Euler(0f, 0f, i * 137.5f) * Vector2.right * ((1f - age) * 24f);
            if (i < embers * charge + 3) mesh.AddBlock(Vector2Int.FloorToInt(rayStart + away), Vector2Int.one, new Color32(240, 140, 50, 255), 0f);
        }

        bool isFull = charge >= 1f;
        float size = 1f + charge * 4f + (isFull ? Mathf.Sin(Time.time * 40f) * 0.8f : 0f);
        for (int y = -6; y <= 6; y++)
        {
            for (int x = -6; x <= 6; x++)
            {
                float share = new Vector2(x, y).magnitude / size;
                if (share <= 1f) mesh.AddBlock(Vector2Int.FloorToInt(rayStart) + new Vector2Int(x, y), Vector2Int.one, share < 0.5f ? new Color32(255, 244, 214, 255) : isFull ? new Color32(255, 176, 70, 255) : new Color32(226, 106, 30, 255), 0f);
            }
        }

        LightManager.Instance.AddGlow(rayStart * PixelScale.UnitsPerPixel, 30 + (int)(charge * 50f), new Color(1.6f, 0.8f, 0.3f) * charge);
    }

    private void DrawRings(PlayerNetworkController owner)
    {
        if (rayLength > 0f) DrawRay();
        if (charge > 0f) DrawCharge();

        foreach (AttackHitbox ring in AttackHitbox.Rings)
        {
            if (!ring.IsRingOf(owner)) continue;

            LaserSettings settings = owner.GetCardController().GetSynergies().laser;
            Vector2 middle = ring.GetShownPlace() / PixelScale.UnitsPerPixel;
            int size = ring.GetRingSize();
            if (size == 0)
            {
                DrawBolt(ring, settings.color);
                continue;
            }

            int reach = size + 2;
            for (int y = -reach; y <= reach; y++)
            {
                for (int x = -reach; x <= reach; x++)
                {
                    float wave = Mathf.Sin(Mathf.Atan2(y, x) * 5f + Time.time * 18f) * 0.6f;
                    float away = Mathf.Abs(new Vector2(x, y).magnitude - size - wave);
                    if (away > 2f) continue;

                    Color color = away < 0.8f ? Color.Lerp(settings.color, Color.white, 0.75f) : away < 1.5f ? settings.color : settings.color * 0.55f;
                    color.a = 1f;
                    mesh.AddBlock(Vector2Int.FloorToInt(middle) + new Vector2Int(x, y), Vector2Int.one, color, 0f);
                }
            }

            LightManager.Instance.AddGlow(ring.GetShownPlace(), size * 5, settings.color * 1.4f);
        }
    }

    // Until the first wall or body, as they're drawn here
    private float GetLength(float reach, PlayerNetworkController owner, Vector2 muzzle, Vector2 aim, LayerMask solidLayers)
    {
        RaycastHit2D wall = Physics2D.Raycast(muzzle, aim, reach, solidLayers);
        float length = wall.collider == null ? reach : wall.distance;
        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            PlayerController player = target.GetPlayerController();
            if (target == owner || player.IsDead()) continue;

            PixelBody body = player.GetPixelBody();
            if (body.TryHitPixel(body.GetPose(), muzzle - (Vector2)body.transform.position, aim, length, 1, out float distance, out _, out _)) length = distance;
        }

        return length;
    }
}
