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

    private static readonly int StatCount = System.Enum.GetValues(typeof(StatID)).Length;

    private readonly NetworkList<int> cards = new(); // CardIDs, in the order he got them
    private readonly float[] added = new float[StatCount];
    private readonly float[] multiplied = new float[StatCount];

    public CardRegistry GetRegistry() { return registry; }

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
    public void TakeAll() { cards.Clear(); }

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
