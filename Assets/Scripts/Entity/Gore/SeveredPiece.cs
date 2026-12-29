using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// One pixel of a piece: its number on the body's canvases, and how torn it is
public struct PiecePixel
{
    public ushort number;
    public byte damage;
}

/// <summary>
/// Anything that came off a body, or the whole body of someone who died. It keeps the pixels, wounds and pose it had at that moment. The
/// server moves it, and it can still be shot apart.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(PolygonCollider2D))]
public class SeveredPiece : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private GoreConfig config;
    [SerializeField] private PlayerLookConfig look;
    [SerializeField] private PixelBody pixelBody;

    public static readonly List<SeveredPiece> All = new(); // Oldest first

    private Rigidbody2D body;
    private PolygonCollider2D shape;
    private PhysicsMaterial2D physicsMaterial;

    private PiecePixel[] pixels;
    private readonly PixelPose pose = new();
    private int lookIndex;
    private Vector2 origin; // This object's middle, in units from the middle of the body it came off
    private float age;
    private bool isReady;

    public PixelBody GetPixelBody() { return pixelBody; }

    /// <summary>
    /// Server only. The owner's middle is where the whole body's middle would be, which for a piece of a piece is off to its side.
    /// </summary>
    public static void Spawn(SeveredPiece prefab, PiecePixel[] pixels, PixelPose pose, int lookIndex, Vector2 bodyCenter, float angle, Vector2 velocity, float spin)
    {
        SeveredPiece piece = Instantiate(prefab);
        piece.pixels = pixels;
        piece.pose.CopyFrom(pose);
        piece.lookIndex = lookIndex;
        piece.origin = PixelBody.GetMiddle(pixels, pose);

        Quaternion turn = Quaternion.Euler(0f, 0f, angle);
        piece.transform.SetPositionAndRotation(bodyCenter + (Vector2)(turn * piece.origin), turn);
        piece.NetworkObject.Spawn(true);

        piece.body.linearVelocity = velocity;
        piece.body.angularVelocity = spin;
        if (All.Count > piece.config.maxPieces) All[0].NetworkObject.Despawn();
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        if (serializer.IsWriter && isReady) pixels = pixelBody.ReadPixels();

        int count = serializer.IsWriter ? pixels.Length : 0;
        serializer.SerializeValue(ref count);
        if (serializer.IsReader) pixels = new PiecePixel[count];

        for (int i = 0; i < count; i++)
        {
            serializer.SerializeValue(ref pixels[i].number);
            serializer.SerializeValue(ref pixels[i].damage);
        }

        for (int i = 0; i < pose.segments.Length; i++) serializer.SerializeValue(ref pose.segments[i]);
        serializer.SerializeValue(ref pose.facing);
        serializer.SerializeValue(ref lookIndex);
        serializer.SerializeValue(ref origin);
    }

    public override void OnNetworkSpawn()
    {
        body = GetComponent<Rigidbody2D>();
        shape = GetComponent<PolygonCollider2D>();
        physicsMaterial = new PhysicsMaterial2D { bounciness = config.pieceBounciness, friction = config.pieceFriction };
        shape.sharedMaterial = physicsMaterial;
        body.gravityScale = config.pieceGravity / -Physics2D.gravity.y;

        pixelBody.Initialize(look, look.GetJumpsuit(lookIndex));
        pixelBody.SetFrozenPose(pose, origin);
        pixelBody.KeepOnly(pixels, config);
        UpdateShape();

        age = 0f;
        isReady = true;
        All.Add(this);
    }

    public override void OnNetworkDespawn() { All.Remove(this); }

    public override void OnDestroy()
    {
        All.Remove(this); // Leaving play mode doesn't always despawn first
        Destroy(physicsMaterial);
        base.OnDestroy();
    }

    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer) return;

        age += Time.fixedDeltaTime;
        if (age >= config.pieceLifetime) NetworkObject.Despawn();
    }

    /// <summary>
    /// Follows a bullet into this piece, turned however it is lying.
    /// </summary>
    public bool TryHitPixel(Vector2 start, Vector2 direction, float maxDistance, int thickness, out float distance, out BodySegment segment, out Vector2Int cell)
    {
        Quaternion back = Quaternion.Inverse(transform.rotation);
        Vector2 localStart = (Vector2)(back * (start - (Vector2)transform.position)) + origin;
        return pixelBody.TryHitPixel(pose, localStart, back * direction, maxDistance, thickness, out distance, out segment, out cell);
    }

    public void Hit(BodySegment segment, Vector2Int cell, Vector2 point, Vector2 direction, AttackData attack)
    {
        if (!IsServer) return;

        Vector2 localDirection = Quaternion.Inverse(transform.rotation) * direction;
        WoundData wound = WoundData.Create(pixelBody, pose, segment, cell, localDirection, attack);
        List<PiecePixel[]> loose = pixelBody.WoundAndSplit(wound, config);
        SendWoundRpc(wound);

        body.AddForceAtPosition(direction * (attack.pieceThrow.GetRandom() * body.mass), point, ForceMode2D.Impulse);
        Vector2 bodyCenter = transform.position - transform.rotation * origin;
        foreach (PiecePixel[] piece in loose)
        {
            Spawn(config.piecePrefab, piece, pose, lookIndex, bodyCenter, transform.eulerAngles.z, body.linearVelocity + direction * attack.pieceThrow.GetRandom(), config.pieceSpin.GetRandom());
        }

        AfterWound();
    }

    [Rpc(SendTo.NotServer)]
    private void SendWoundRpc(WoundData wound)
    {
        pixelBody.WoundAndSplit(wound, config);
        AfterWound();
    }

    private void AfterWound()
    {
        if (pixelBody.ReadPixels().Length > 0) UpdateShape();
        else if (IsServer) NetworkObject.Despawn();
    }

    private void UpdateShape() { shape.SetPath(0, pixelBody.GetOutline(pose, origin)); }
}
