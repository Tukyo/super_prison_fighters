using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

// One bullet hole. Every machine tears the same pixels from the same numbers
public struct WoundData : INetworkSerializable
{
    public BodySegment segment;
    public byte x; // On the body's canvas
    public byte y;
    public byte size; // Pixels across
    public byte depth;
    public ushort seed; // Its ragged edge

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref segment);
        serializer.SerializeValue(ref x);
        serializer.SerializeValue(ref y);
        serializer.SerializeValue(ref size);
        serializer.SerializeValue(ref depth);
        serializer.SerializeValue(ref seed);
    }
}

/// <summary>
/// The server decides where a bullet tears the body and tells everyone. The list of wounds is the whole story, so someone who joins late
/// gets the list and ends up with the same body.
/// </summary>
[RequireComponent(typeof(HealthController))]
public class PlayerDamageController : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private GoreConfig config;
    [SerializeField] private PixelBody pixelBody;

    private HealthController healthController;
    private readonly List<WoundData> wounds = new();

    public int GetWoundCount() { return wounds.Count; }

    public override void OnNetworkSpawn()
    {
        healthController = GetComponent<HealthController>();

        if (!IsServer) return;

        wounds.Clear();
        healthController.OnRespawned += Heal;
    }

    protected override void OnNetworkPostSpawn()
    {
        foreach (WoundData wound in wounds) pixelBody.Wound(wound, config);
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer) healthController.OnRespawned -= Heal;
    }

    protected override void OnSynchronize<T>(ref BufferSerializer<T> serializer)
    {
        int count = wounds.Count;
        serializer.SerializeValue(ref count);
        if (serializer.IsReader) wounds.Clear();

        for (int i = 0; i < count; i++)
        {
            WoundData wound = serializer.IsReader ? default : wounds[i];
            wound.NetworkSerialize(serializer);
            if (serializer.IsReader) wounds.Add(wound);
        }
    }

    /// <summary>
    /// Tears the body at the pixel a bullet hit. Only the server's copy counts.
    /// </summary>
    public void HitBody(PixelPose pose, BodySegment segment, Vector2Int cell, Vector2 direction, AttackData attack)
    {
        if (!IsServer) return;

        cell = pixelBody.PushCell(pose, cell, segment, direction, attack.woundReach.GetRandom());

        WoundData wound = new()
        {
            segment = segment,
            x = (byte)cell.x,
            y = (byte)cell.y,
            size = (byte)attack.woundSize.GetRandom(),
            depth = (byte)attack.woundDepth.GetRandom(),
            seed = (ushort)Random.Range(0, ushort.MaxValue)
        };

        AddWound(wound);
        SendWoundRpc(wound);
    }

    private void AddWound(WoundData wound)
    {
        wounds.Add(wound);
        pixelBody.Wound(wound, config);
    }

    private void Heal()
    {
        ClearWounds();
        SendHealRpc();
    }

    private void ClearWounds()
    {
        wounds.Clear();
        pixelBody.ClearWounds();
    }

    [Rpc(SendTo.NotServer)]
    private void SendWoundRpc(WoundData wound) { AddWound(wound); }

    [Rpc(SendTo.NotServer)]
    private void SendHealRpc() { ClearWounds(); }
}
