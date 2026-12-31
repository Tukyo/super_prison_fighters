using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public enum RoundPhase
{
    Alone, // No rounds, and everyone respawns
    Break, // The next one is about to start
    Fighting,
    Settling, // One side is left. Waiting to see if it stays alive
    Over // Someone won the match
}

/// <summary>
/// Runs the match: whoever is left wins the round, and enough rounds win the match. Only the server's does anything.
/// </summary>
public class RoundManager : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RoundConfig config;
    [SerializeField] private HatchManager hatchManager;

    public static RoundManager Instance { get; private set; }

    private readonly Dictionary<ulong, int> wins = new(); // By side
    private readonly List<PlayerNetworkController> fighters = new();
    private readonly HashSet<ulong> sides = new();
    private readonly HashSet<ulong> aliveSides = new();
    private RoundPhase phase = RoundPhase.Alone;
    private int round;
    private float phaseTime; // Seconds since it began
    private ulong lastSide; // The one that's left
    private bool isCountingDummies; // To try it out alone

    public RoundPhase GetPhase() { return phase; }
    public int GetRound() { return round; }
    public IReadOnlyDictionary<ulong, int> GetWins() { return wins; }
    public bool IsCountingDummies() { return isCountingDummies; }
    public void SetCountingDummies(bool isCounting) { isCountingDummies = isCounting; }

    void Awake() { Instance = this; }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // Everyone for himself. This is the only place that would know about teams
    private static ulong GetSide(PlayerNetworkController fighter) { return fighter.NetworkObjectId; }

    // Someone who comes in the middle of a match watches until the next round
    public static bool HasToWait(Component player)
    {
        bool isRunning = Instance != null && Instance.phase != RoundPhase.Alone;
        return isRunning && !player.TryGetComponent(out PlayerDummyController _);
    }

    void FixedUpdate()
    {
        NetworkManager network = NetworkManager.Singleton;
        if (network == null || !network.IsServer || !hatchManager.IsSpawned) return;

        CountSides();
        phaseTime += Time.fixedDeltaTime;
        if (phase != RoundPhase.Alone && phase != RoundPhase.Over && sides.Count < 2)
        {
            EndMatch();
            return;
        }

        switch (phase)
        {
            case RoundPhase.Alone:
                if (sides.Count >= 2) StartMatch();
                break;
            case RoundPhase.Break:
                if (phaseTime >= (round == 0 ? config.startTime : config.breakTime)) StartRound();
                break;
            case RoundPhase.Fighting:
                if (aliveSides.Count <= 1) Settle();
                break;
            case RoundPhase.Settling:
                WatchLastSide();
                break;
            case RoundPhase.Over:
                if (phaseTime >= config.endTime) Leave();
                break;
        }
    }

    // Leaving counts as dying, because he isn't in the list anymore
    private void CountSides()
    {
        fighters.Clear();
        sides.Clear();
        aliveSides.Clear();
        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            bool isDummy = player.TryGetComponent(out PlayerDummyController _);
            if (isDummy && !isCountingDummies) continue;

            fighters.Add(player);
            sides.Add(GetSide(player));
            if (!player.GetHealthController().IsDead()) aliveSides.Add(GetSide(player));
        }
    }

    private void SetPhase(RoundPhase newPhase)
    {
        phase = newPhase;
        phaseTime = 0f;
    }

    #region MATCH
    private void StartMatch()
    {
        wins.Clear();
        round = 0;
        SetPhase(RoundPhase.Break);
    }

    // Whoever is still here, also when everyone else left
    private void EndMatch()
    {
        hatchManager.StopTimer();
        SetPhase(RoundPhase.Over);
        Debug.Log("Match over after round " + round);
    }

    private void Leave()
    {
        if (ConnectionManager.Instance.IsFromMenu())
        {
            enabled = false; // The arena is on its way out
            ConnectionManager.Instance.GoBackToCells();
            return;
        }

        // An arena started directly has no cells to go back to
        SetPhase(RoundPhase.Alone);
        foreach (PlayerNetworkController fighter in fighters)
        {
            HealthController health = fighter.GetHealthController();
            health.SetRespawning(true);
            if (health.IsDead()) health.Revive();
        }

        hatchManager.StartAlone();
    }
    #endregion

    #region ROUND
    // Bodies and blood stay for the whole match. Only what someone could pick up goes
    private void StartRound()
    {
        round++;
        DroppedObject.ClearAll();
        hatchManager.StartRound(round);

        List<Vector2> places = LevelManager.ListSpawnPoints();
        for (int i = 0; i < fighters.Count; i++)
        {
            if (i % places.Count == 0) Shuffle(places);
            Place(fighters[i], places[i % places.Count]);
        }

        SetPhase(RoundPhase.Fighting);
        Debug.Log("Round " + round);
    }

    private static void Place(PlayerNetworkController fighter, Vector2 place)
    {
        HealthController health = fighter.GetHealthController();
        health.SetRespawning(false);
        fighter.GetPlayerController().SetSpawnPosition(place);
        if (fighter.GetWeaponController() != null) fighter.GetWeaponController().TakeAway();
        health.Revive();
    }

    private static void Shuffle(List<Vector2> places)
    {
        for (int i = places.Count - 1; i > 0; i--)
        {
            int other = Random.Range(0, i + 1);
            (places[i], places[other]) = (places[other], places[i]);
        }
    }

    private void Settle()
    {
        if (aliveSides.Count == 0)
        {
            EndInTie();
            return;
        }

        foreach (ulong side in aliveSides) lastSide = side;
        SetPhase(RoundPhase.Settling);
    }

    private void WatchLastSide()
    {
        bool isAlive = aliveSides.Contains(lastSide);
        if (!isAlive && phaseTime < config.tieTime) EndInTie();
        else if (!isAlive || phaseTime >= config.settleTime) Win(lastSide);
    }

    private void EndInTie()
    {
        Debug.Log("Round " + round + " is a tie");
        StartBreak();
    }

    private void Win(ulong side)
    {
        wins.TryGetValue(side, out int count);
        wins[side] = count + 1;
        Debug.Log("Round " + round + " goes to " + side + ", who has " + wins[side]);

        if (wins[side] >= config.roundsToWin) EndMatch();
        else StartBreak();
    }

    private void StartBreak()
    {
        hatchManager.StopTimer();
        SetPhase(RoundPhase.Break);
    }
    #endregion
}
