using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Something lying around that a player can have. The server moves it. Bullets treat it like a piece of the level that can be knocked
/// around, so it never breaks.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PolygonCollider2D))]
public abstract class DroppedObject : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] protected WeaponHandlingConfig handling;
    [SerializeField] private PlayerLookConfig look;
    [SerializeField] protected PixelBody pixelBody;

    [Header("Settings")]
    [SerializeField] private float hitPush = 7f; // Speed a bullet gives it
    [SerializeField] private float hitLift = 9f; // And how much of a hop
    [SerializeField] private float hitSpin = 500f; // Degrees per second, either way

    protected static readonly List<DroppedObject> All = new(); // Oldest first

    private const float BodyHalfHeight = 22f; // Pixels from someone's middle to his feet

    protected Rigidbody2D body;
    private float facing;
    private byte[] stains; // The blood on it when it was dropped, or when someone joined
    private bool isReady;
    private float glintOffset;
    private float lastDropSound = float.NegativeInfinity;
    private int bouncesLeft; // Server only. Of a kick with the right cards

    protected abstract ItemLookData GetLook();
    protected abstract ItemDrawing GetDrawing();
    protected abstract ItemDrawing GetShape(); // Where blood can go
    protected abstract bool IsGlinting();
    protected abstract SoundID GetDropSound();
    protected abstract float GetDropPitch();
    protected virtual uint GetPaint() { return 0; }
    protected virtual bool HasLine() { return false; }
    protected virtual bool IsStuckInSomeone() { return false; }
    public virtual bool IsSmall() { return false; } // A kick finds it at his feet, without hitting it exactly

    protected float GetFacing() { return facing; }
    public float GetGravity() { return handling.matter.gravity; }
    public uint[] ReadStains() { return pixelBody.ReadStains(); }

    // Server only
    protected void Launch(float newFacing, Vector2 velocity, float spin, uint[] newStains)
    {
        facing = newFacing;
        stains = LevelPixels.Pack(newStains);
        NetworkObject.Spawn(true);

        body.linearVelocity = velocity;
        body.angularVelocity = spin;
    }

    // Server only
    public static void ClearAll()
    {
        while (All.Count > 0) All[0].NetworkObject.Despawn();
    }

    // Server only
    public static void ListAll(List<DroppedObject> found)
    {
        found.Clear();
        found.AddRange(All);
    }

    // Server only
    public static void BlastAll(BlastMap map, ExplosionData data, PlayerNetworkController owner)
    {
        foreach (DroppedObject dropped in All)
        {
            float share = map.GetShare(Vector2Int.FloorToInt(dropped.body.position / PixelScale.UnitsPerPixel));
            float weight = dropped.handling.matter.materials.Get(MaterialID.Metal).weight;
            if (share > 0f) dropped.TakeBlast(map.GetPush(dropped.body.position, share, weight, data), data.spin.GetRandom() * share, owner);
        }
    }

    protected virtual void TakeBlast(Vector2 velocity, float spin, PlayerNetworkController owner)
    {
        body.linearVelocity += velocity;
        body.angularVelocity += spin;
    }

    public bool IsPartlyIn(RectInt area)
    {
        List<Vector2Int> places = new();
        ListPixels(places);
        return places.Exists(area.Contains);
    }

    // Server only. Whatever is only partly in there melts all the way
    public static void MeltAll(RectInt area)
    {
        List<Vector2Int> places = new();
        for (int i = All.Count - 1; i >= 0; i--)
        {
            All[i].ListPixels(places);
            if (!places.Exists(area.Contains)) continue;

            MatterManager.Instance.AddSlag(places, 1f);
            All[i].NetworkObject.Despawn();
        }
    }

    // Where it's drawn, in pixels from the middle of the world
    protected void ListPixels(List<Vector2Int> places)
    {
        places.Clear();
        ItemDrawing drawing = GetShape();
        for (int i = 0; i < drawing.pixels.Length; i++)
        {
            if (drawing.pixels[i] == 0) continue;

            Vector2 cell = new(i % PixelBody.CanvasWidth + 0.5f, i / PixelBody.CanvasWidth + 0.5f);
            Vector2 away = cell - drawing.bounds.center;
            away.x *= facing;
            Vector2 place = transform.position + transform.rotation * (away * PixelScale.UnitsPerPixel);
            places.Add(Vector2Int.FloorToInt(place / PixelScale.UnitsPerPixel));
        }
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        if (serializer.IsWriter && isReady) stains = LevelPixels.Pack(ReadStains());
        serializer.SerializeValue(ref facing);
        serializer.SerializeValue(ref stains);
    }

    public override void OnNetworkSpawn()
    {
        body = GetComponent<Rigidbody2D>();
        body.gravityScale = GetGravity() / -Physics2D.gravity.y;

        pixelBody.Initialize(look);
        pixelBody.SetWeapon(GetLook(), GetDrawing(), GetPaint());
        pixelBody.SetWeaponShape(GetShape());
        GetComponent<PolygonCollider2D>().SetPath(0, pixelBody.ShowWeaponAlone(facing));

        uint[] amounts = new uint[PixelBody.TotalPixels];
        LevelPixels.Unpack(stains, amounts);
        pixelBody.SetStains(amounts);
        glintOffset = Random.Range(0f, handling.glintInterval);
        isReady = true;
        All.Add(this);
    }

    public override void OnNetworkDespawn() { All.Remove(this); }

    public override void OnDestroy()
    {
        All.Remove(this);
        base.OnDestroy();
    }

    // Units from the line between someone's head and his feet
    protected float GetDistance(Vector2 center)
    {
        float halfHeight = BodyHalfHeight * PixelScale.UnitsPerPixel;
        Vector2 place = transform.position;
        return Vector2.Distance(place, new Vector2(center.x, Mathf.Clamp(place.y, center.y - halfHeight, center.y + halfHeight)));
    }

    // Server only, each tick, in something thicker than air
    protected void SlowDown(float density)
    {
        MaterialData metal = handling.matter.materials.Get(MaterialID.Metal);
        body.linearVelocity *= Flight.GetSpeedLeft(metal, density, body.linearVelocity.magnitude * Time.fixedDeltaTime);
    }

    protected bool IsLevel(Collision2D collision) { return (handling.solidLayers & (1 << collision.gameObject.layer)) != 0; }

    // Server only. Louder the harder it hits
    protected void SoundLanding(Collision2D collision)
    {
        if (Time.time - lastDropSound < handling.dropPause) return;

        // Only toward what it hits, so sliding along the floor is silent
        ContactPoint2D contact = collision.GetContact(0);
        float speed = Mathf.Abs(Vector2.Dot(contact.relativeVelocity, contact.normal));
        if (speed < handling.dropSpeeds.Min) return;

        lastDropSound = Time.time;
        float strength = Mathf.Pow(Mathf.InverseLerp(handling.dropSpeeds.Min, handling.dropSpeeds.Max, speed), handling.dropCurve);
        SoundDropRpc(contact.point, Mathf.Lerp(handling.quietestDrop, 1f, strength));
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void SoundDropRpc(Vector2 place, float loudness) { AudioManager.Instance.PlayPitched(GetDropSound(), place, loudness, GetDropPitch()); }

    void Update()
    {
        if (!isReady || !IsSpawned) return;

        float time = Mathf.Repeat(Time.time + glintOffset, handling.glintInterval) / handling.glintTime;
        float glint = IsGlinting() && !HasLine() && time < 1f ? Mathf.Sin(time * Mathf.PI) : 0f;
        pixelBody.SetPickUpLook(HasLine() ? 1f : 0f, glint);
    }

    // Server only. The closest one someone could kick. Null for none
    public static DroppedObject FindAtFeet(Vector2 center, float reach)
    {
        DroppedObject nearest = null;
        foreach (DroppedObject dropped in All)
        {
            float distance = dropped.GetDistance(center);
            if (distance > reach || dropped.IsStuckInSomeone()) continue;

            nearest = dropped;
            reach = distance;
        }

        return nearest;
    }

    // Server only. Off the floor, by a kick that sends it flying
    public virtual void KickAway(PlayerNetworkController kicker, Vector2 velocity, float momentum)
    {
        const float lift = 6f; // Pixels, so it doesn't scrape along

        body.position += Vector2.up * (lift * PixelScale.UnitsPerPixel);
        body.linearVelocity = velocity;
        body.angularVelocity = -Mathf.Sign(velocity.x) * handling.throwSpin;

        PlayerCardController cards = kicker.GetCardController();
        bool isPinball = cards.GetSynergyCount(SynergyID.Pinball) > 0;
        bouncesLeft = isPinball ? Mathf.RoundToInt(cards.GetStat(StatID.Bullet_Bounces, 0f)) : 0;
    }

    // Server only, when it hits the level. Like a bullet with the same cards. False once it can't anymore
    protected bool TryBounce(Collision2D collision)
    {
        if (bouncesLeft == 0) return false;

        Vector2 normal = collision.GetContact(0).normal;
        Vector2 velocity = collision.relativeVelocity; // From before it hit
        if (Vector2.Dot(velocity, normal) > 0f) velocity = -velocity;
        if (velocity.magnitude < handling.dangerousSpeed)
        {
            bouncesLeft = 0;
            return false;
        }

        bouncesLeft--;
        MaterialData rubber = handling.matter.materials.Get(MaterialID.Rubber);
        body.linearVelocity = Flight.Bounce(velocity, normal, rubber.bounciness, rubber.friction);
        return true;
    }

    public void Hit(Vector2 point, Vector2 direction)
    {
        if (!IsServer) return;

        body.AddForceAtPosition(direction * (hitPush * body.mass), point, ForceMode2D.Impulse);
        body.linearVelocity = new Vector2(body.linearVelocity.x, hitLift);
        body.angularVelocity = Random.Range(-hitSpin, hitSpin);
    }
}
