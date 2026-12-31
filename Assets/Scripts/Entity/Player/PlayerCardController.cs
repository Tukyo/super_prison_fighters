using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

/// <summary>
/// The cards a player has, and what they make of his numbers. Only the server gives them out, but every machine knows them, so a client
/// moves and shoots the same as the server.
/// </summary>
public class PlayerCardController : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private CardRegistry registry;
    [SerializeField] private CardConfig config;

    private static readonly int StatCount = System.Enum.GetValues(typeof(StatID)).Length;

    private readonly NetworkList<int> cards = new(); // CardIDs, in the order he got them
    private readonly float[] added = new float[StatCount];
    private readonly float[] multiplied = new float[StatCount];

    private int[] offered = System.Array.Empty<int>(); // CardIDs he can choose from now. Only the server and his own machine know them
    private float botPickAt;

    public CardRegistry GetRegistry() { return registry; }
    public IReadOnlyList<int> GetOffered() { return offered; }
    public bool HasToPick() { return offered.Length > 0; }

    public override void OnNetworkSpawn()
    {
        cards.OnListChanged += HandleChanged;
        CountUp();
    }

    public override void OnNetworkDespawn() { cards.OnListChanged -= HandleChanged; }

    private void HandleChanged(NetworkListEvent<int> change) { CountUp(); }

    /// <summary>
    /// What a number is for this player. Normal is what it is for someone without cards.
    /// </summary>
    public float GetStat(StatID stat, float normal)
    {
        int index = (int)stat;
        return (normal + added[index]) * (1f + multiplied[index]);
    }

    public int Count(CardID id)
    {
        int count = 0;
        foreach (int card in cards)
        {
            if (card == (int)id) count++;
        }

        return count;
    }

    // Server only
    public void Give(CardID id)
    {
        if (registry.Get(id).isUnique && Count(id) > 0) return;
        cards.Add((int)id);
    }

    // Server only
    public void TakeAll()
    {
        cards.Clear();
        offered = System.Array.Empty<int>();
    }

    #region CHOOSING
    // Server only
    public void Deal()
    {
        offered = Draw();
        if (TryGetComponent(out PlayerDummyController _)) botPickAt = Time.time + config.botPickTime.GetRandom();
        else OfferRpc(offered);
    }

    [Rpc(SendTo.Owner)]
    private void OfferRpc(int[] ids) { offered = ids; }

    // By the person at this machine
    public void Choose(int place)
    {
        ChooseRpc(place);
        if (!IsServer) offered = System.Array.Empty<int>();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void ChooseRpc(int place)
    {
        if (place < 0 || place >= offered.Length) return;

        Give((CardID)offered[place]);
        offered = System.Array.Empty<int>();
    }

    void FixedUpdate()
    {
        bool isBotReady = IsSpawned && IsServer && HasToPick() && botPickAt > 0f && Time.time >= botPickAt;
        if (isBotReady) ChooseRpc(Random.Range(0, offered.Length));
    }

    // All different, and none he can't use anymore
    private int[] Draw()
    {
        List<CardRegistry.Entry> left = new();
        foreach (CardRegistry.Entry entry in registry.entries)
        {
            if (!entry.data.isUnique || Count(entry.id) == 0) left.Add(entry);
        }

        int[] drawn = new int[Mathf.Min(config.count, left.Count)];
        for (int i = 0; i < drawn.Length; i++)
        {
            CardRarity rarity = PickRarity(left);
            List<CardRegistry.Entry> matching = left.FindAll(entry => entry.data.rarity == rarity);
            CardRegistry.Entry picked = matching[Random.Range(0, matching.Count)];
            left.Remove(picked);
            drawn[i] = (int)picked.id;
        }

        return drawn;
    }

    // Only one that still has cards
    private CardRarity PickRarity(List<CardRegistry.Entry> left)
    {
        float total = 0f;
        HashSet<CardRarity> rarities = new();
        foreach (CardRegistry.Entry entry in left)
        {
            if (rarities.Add(entry.data.rarity)) total += config.odds[(int)entry.data.rarity];
        }

        float place = Random.value * total;
        CardRarity picked = left[0].data.rarity;
        foreach (CardRarity rarity in rarities)
        {
            picked = rarity;
            place -= config.odds[(int)rarity];
            if (place < 0f) break;
        }

        return picked;
    }
    #endregion

    private void CountUp()
    {
        System.Array.Clear(added, 0, StatCount);
        System.Array.Clear(multiplied, 0, StatCount);

        for (int i = 0; i < cards.Count; i++)
        {
            if (HasBefore(i)) continue; // Counted along with the first one

            CardID id = (CardID)cards[i];
            int count = Count(id);
            foreach (StatChange change in registry.Get(id).changes)
            {
                int copies = change.isOnlyOnce ? 1 : count;
                int index = (int)change.stat;
                added[index] += change.add * copies;
                multiplied[index] = (1f + multiplied[index]) * GetFactor(change, copies) - 1f; // Counted from 0, so no cards is all zeros
            }
        }
    }

    // Getting less of something never reaches nothing
    private static float GetFactor(StatChange change, int copies)
    {
        if (change.multiply <= 1f) return Mathf.Pow(change.multiply, copies);

        float factor = 1f;
        float share = 1f;
        for (int i = 0; i < copies; i++)
        {
            factor += (change.multiply - 1f) * share;
            share *= change.falloff;
        }

        return factor;
    }

    private bool HasBefore(int place)
    {
        for (int i = 0; i < place; i++)
        {
            if (cards[i] == cards[place]) return true;
        }

        return false;
    }
}
