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
    [SerializeField] private SynergyConfig synergies;
    [SerializeField] private PlayerCardMarks marks;

    private static readonly int StatCount = System.Enum.GetValues(typeof(StatID)).Length;
    private static readonly int SynergyCount = System.Enum.GetValues(typeof(SynergyID)).Length;

    private readonly NetworkList<int> cards = new(); // CardIDs, in the order he got them
    private readonly float[] added = new float[StatCount];
    private readonly float[] multiplied = new float[StatCount];
    private readonly int[] synergyCounts = new int[SynergyCount];
    private readonly NetworkVariable<ulong> markedPlayer = new(); // By the Snitch. 0 for nobody

    private int[] offered = System.Array.Empty<int>(); // CardIDs he can choose from now. Only the server and his own machine know them
    private int picksLeft; // Of those
    private float botPickAt;
    private float nextStorm; // Server only
    private DroppedWeapon pet; // The same. The shiv at his shoulder
    private float nextPet;
    private int raysCalled; // In this round

    // Only on the machine of whoever has the card
    private bool hasHatch;
    private Vector2 hatchMouth;
    private Vector2 hatchWay;

    public CardConfig GetConfig() { return config; }
    public CardRegistry GetRegistry() { return registry; }
    public SynergyConfig GetSynergies() { return synergies; }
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

    /// <summary>
    /// How often he has everything it takes. 0 when something is missing.
    /// </summary>
    public int GetSynergyCount(SynergyID id) { return synergyCounts[(int)id]; }

    // What he smuggled in for this round
    public bool TryGetContraband(out WeaponID weapon)
    {
        int count = Count(CardID.Contraband);
        weapon = count == 0 ? WeaponID.Fists : config.contraband.weapons[Mathf.Min(count, config.contraband.weapons.Length) - 1];
        return count > 0;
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

    #region ONCE A ROUND
    // Server only
    public void StartRound() { raysCalled = 0; }

    // Server only. The Warden's
    public void UseAbility(Vector2 place)
    {
        CallRay(place);
        bool isReady = GetSynergyCount(SynergyID.Blade_Storm) > 0 && Time.time >= nextStorm;
        if (!isReady) return;

        nextStorm = Time.time + synergies.bladeStorm.cooldown;
        DroppedWeapon.StartStorm(GetComponent<PlayerNetworkController>());
    }

    private void KeepPet()
    {
        if (!IsSpawned || !IsServer || GetSynergyCount(SynergyID.Floating_Shiv) == 0) return;

        PlayerNetworkController self = GetComponent<PlayerNetworkController>();
        bool isGone = pet == null || !pet.IsSpawned || !pet.IsPetOf(self);
        if (!isGone) nextPet = Time.time + 2f;
        if (!isGone || Time.time < nextPet || self.GetPlayerController().IsDead() || self.GetPlayerController().IsHeld()) return;

        pet = self.GetWeaponController().SpawnPet(synergies.floatingShiv.weapon);
    }

    private void CallRay(Vector2 place)
    {
        if (raysCalled >= Count(CardID.Warden)) return;

        raysCalled++;
        MeltRayManager.Instance.CallDown(place, GetComponent<PlayerNetworkController>());
    }

    // Server only. Everyone knows it, because everyone shows his bullets
    public void MarkPlayer(ulong player) { markedPlayer.Value = player; }

    public bool TryGetMarked(out PlayerNetworkController marked)
    {
        marked = markedPlayer.Value == 0 ? null : PlayerNetworkController.All.Find(player => player.NetworkObjectId == markedPlayer.Value);
        return marked != null;
    }

    [Rpc(SendTo.Owner)]
    public void MarkHatchRpc(bool isShown, Vector2 mouth, Vector2 way)
    {
        hasHatch = isShown;
        hatchMouth = mouth;
        hatchWay = way;
    }

    void Update()
    {
        if (!IsSpawned || !GetComponent<PlayerNetworkController>().IsPlayedHere()) return;

        TryGetMarked(out PlayerNetworkController marked);
        marks.Show(config, marked, hasHatch, hatchMouth, hatchWay);
    }
    #endregion

    #region CHOOSING
    // Server only
    public void Deal()
    {
        offered = Draw();
        picksLeft = CountPicks();
        if (TryGetComponent(out PlayerDummyController _)) botPickAt = Time.time + config.botPickTime.GetRandom();
        else OfferRpc(offered);
    }

    [Rpc(SendTo.Owner)]
    private void OfferRpc(int[] ids)
    {
        offered = ids;
        picksLeft = CountPicks();
    }

    private int CountPicks() { return Mathf.Min(1 + Count(CardID.Loaded_Deck), offered.Length); }

    // The rest stay, if he still gets one of them
    private void TakeOffered(int place)
    {
        picksLeft--;
        List<int> rest = new(offered);
        rest.RemoveAt(place);
        offered = picksLeft > 0 ? rest.ToArray() : System.Array.Empty<int>();
    }

    // By the person at this machine
    public void Choose(int place)
    {
        ChooseRpc(place);
        if (!IsServer) TakeOffered(place);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
    private void ChooseRpc(int place)
    {
        if (place < 0 || place >= offered.Length) return;

        Give((CardID)offered[place]);
        TakeOffered(place);
    }

    void FixedUpdate()
    {
        KeepPet();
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
        CountSynergies();
        GetComponent<PlayerController>().SetMetalBones(Count(CardID.Adamantium) > 0, config.adamantium.bones);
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

    private void CountSynergies()
    {
        foreach (SynergyRecipe recipe in synergies.recipes)
        {
            int count = int.MaxValue;
            foreach (CardID card in recipe.cards) count = Mathf.Min(count, Count(card));
            synergyCounts[(int)recipe.id] = count;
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
