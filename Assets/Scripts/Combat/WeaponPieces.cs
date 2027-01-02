using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A thrown weapon that broke, on its way back together. Its pieces fly off, circle whoever threw it if his cards hold them up, and end up
/// in his hand again. Every machine moves its own, and only the server's hit anyone.
/// </summary>
public class WeaponPieces
{
    private enum Step
    {
        Flying_Off,
        Circling,
        Fired,
        Coming_Back,
        Home
    }

    private class Piece
    {
        public readonly List<Vector2> pixels = new(); // From its middle
        public readonly List<uint> colors = new(); // MatterColors
        public Vector2 place; // Units
        public Vector2 velocity;
        public float turn; // Degrees
        public float spin;
        public float since; // When this step began
        public Step step;
    }

    private readonly PlayerNetworkController owner;
    private readonly ReassemblySettings settings;
    private readonly LayerMask solidLayers;
    private readonly List<Piece> pieces = new();
    private readonly float circlesUntil;
    private int nextFired;

    public bool IsWhole() { return pieces.TrueForAll(piece => piece.step == Step.Home); }
    public int Count() { return pieces.Count; }
    private bool IsOwnerThere() { return owner != null && owner.IsSpawned && !owner.GetPlayerController().IsDead(); }

    // The places are in pixels from the middle of the world. What's close together stays together
    public WeaponPieces(List<Vector2Int> places, List<Color32> colors, Vector2 way, int seed, bool isCircling, PlayerNetworkController newOwner, ReassemblySettings newSettings, LayerMask newSolidLayers)
    {
        owner = newOwner;
        settings = newSettings;
        solidLayers = newSolidLayers;
        circlesUntil = isCircling ? Time.time + settings.circleTime : 0f;

        Dictionary<Vector2Int, List<int>> groups = new();
        for (int i = 0; i < places.Count; i++)
        {
            Vector2Int group = new(Mathf.FloorToInt(places[i].x / (float)settings.pieceSize), Mathf.FloorToInt(places[i].y / (float)settings.pieceSize));
            if (!groups.TryGetValue(group, out List<int> members)) groups[group] = members = new List<int>();
            members.Add(i);
        }

        Unity.Mathematics.Random random = Unity.Mathematics.Random.CreateFromIndex((uint)seed);
        foreach (List<int> members in groups.Values)
        {
            Vector2 middle = Vector2.zero;
            foreach (int member in members) middle += (Vector2)places[member] / members.Count;

            Piece piece = new() { place = middle * PixelScale.UnitsPerPixel, spin = random.NextFloat(-900f, 900f), since = Time.time };
            foreach (int member in members)
            {
                piece.pixels.Add(places[member] - middle);
                piece.colors.Add(MatterColors.Pack(colors[member], MaterialID.Metal));
            }

            piece.velocity = (Vector2)(Quaternion.Euler(0f, 0f, random.NextFloat(-settings.spread, settings.spread)) * way) * (settings.flyOffSpeed * random.NextFloat(0.6f, 1.15f));
            pieces.Add(piece);
        }
    }

    // Around him, so it's there when they can't get back together
    public Vector2 GetMiddle()
    {
        Vector2 middle = Vector2.zero;
        foreach (Piece piece in pieces) middle += piece.place / pieces.Count;
        return middle;
    }

    // Each tick
    public void Move(float deltaTime)
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            Piece piece = pieces[i];
            if (piece.step == Step.Home) continue;

            float age = Time.time - piece.since;
            bool canCircle = Time.time < circlesUntil && IsOwnerThere();
            if (piece.step == Step.Flying_Off && age > settings.flyOffTime || piece.step == Step.Fired && age > settings.firedTime) Change(piece, canCircle ? Step.Circling : Step.Coming_Back);
            if (piece.step == Step.Circling && !canCircle) Change(piece, Step.Coming_Back);

            if (piece.step == Step.Flying_Off) piece.velocity *= Mathf.Exp(-4f * deltaTime);
            if (piece.step == Step.Circling) Circle(piece, i, deltaTime);
            if (piece.step == Step.Coming_Back && IsOwnerThere()) ComeBack(piece, age, deltaTime);
            if (piece.step is Step.Flying_Off or Step.Fired) StopAtWall(piece, deltaTime);

            piece.place += piece.velocity * deltaTime;
            piece.turn += piece.spin * deltaTime;
        }
    }

    private static void Change(Piece piece, Step step)
    {
        piece.step = step;
        piece.since = Time.time;
    }

    private void Circle(Piece piece, int index, float deltaTime)
    {
        const float pull = 14f; // Of the way there, per second

        float angle = Time.time * settings.turnSpeed + 360f * index / pieces.Count;
        Vector2 wanted = (Vector2)owner.transform.position + (Vector2)(Quaternion.Euler(0f, 0f, angle) * Vector2.right) * settings.radius;
        piece.velocity = Vector2.ClampMagnitude((wanted - piece.place) * pull, settings.comeBackSpeed * 1.4f);
    }

    // Slowly first, and then faster and faster into his hand
    private void ComeBack(Piece piece, float age, float deltaTime)
    {
        const float reach = 0.35f; // Units
        const float fullSpeedAfter = 0.35f; // Seconds

        Vector2 hand = (Vector2)owner.transform.position + owner.GetPlayerController().GetShoulderOffset();
        Vector2 way = hand - piece.place;
        float speed = settings.comeBackSpeed * Mathf.Clamp(age / fullSpeedAfter, 0.15f, 1f);
        if (way.magnitude <= Mathf.Max(reach, speed * deltaTime))
        {
            piece.place = hand;
            piece.velocity = Vector2.zero;
            Change(piece, Step.Home);
            return;
        }

        piece.velocity = Vector2.Lerp(piece.velocity, way.normalized * speed, 1f - Mathf.Exp(-14f * deltaTime));
    }

    private void StopAtWall(Piece piece, float deltaTime)
    {
        RaycastHit2D wall = Physics2D.Raycast(piece.place, piece.velocity, piece.velocity.magnitude * deltaTime + 0.06f, solidLayers);
        if (wall.collider != null) piece.velocity = Vector2.Reflect(piece.velocity, wall.normal) * 0.4f;
    }

    // The next one that circles him. False when none does
    public bool TryFire(Vector2 aim)
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            Piece piece = pieces[(nextFired + i) % pieces.Count];
            if (piece.step != Step.Circling) continue;

            nextFired = (nextFired + i + 1) % pieces.Count;
            Vector2 point = owner.GetPlayerController().GetAimPoint();
            Vector2 way = Vector2.Distance(point, piece.place) > 1f ? (point - piece.place).normalized : aim;
            piece.velocity = way * settings.firedSpeed;
            Change(piece, Step.Fired);
            return true;
        }

        return false;
    }

    // Where one of them goes in this tick. False when it isn't dangerous
    public bool TryGetStrike(int index, float deltaTime, out Vector2 from, out Vector2 way, out float distance)
    {
        Piece piece = pieces[index];
        from = piece.place;
        distance = piece.velocity.magnitude * deltaTime;
        way = distance > 0f ? piece.velocity.normalized : Vector2.zero;
        return piece.step != Step.Home && distance > 0.02f;
    }

    public void Draw(PixelMesh mesh)
    {
        float late = Time.time - Time.fixedTime;
        foreach (Piece piece in pieces)
        {
            if (piece.step == Step.Home) continue;

            Vector2 middle = (piece.place + piece.velocity * late) / PixelScale.UnitsPerPixel;
            Quaternion turn = Quaternion.Euler(0f, 0f, piece.turn);
            for (int i = 0; i < piece.pixels.Count; i++) mesh.AddBlock(Vector2Int.FloorToInt(middle + (Vector2)(turn * piece.pixels[i])), Vector2Int.one, MatterColors.GetColor(piece.colors[i]), 0f);
        }
    }
}
