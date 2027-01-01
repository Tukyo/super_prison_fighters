using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public enum RoundPhase
{
    Alone, // No rounds, and everyone respawns
    Break, // The next one is about to start
    Arriving, // Everyone appears, and can't do anything yet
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
    [SerializeField] private ArrivalConfig arrival;
    [SerializeField] private MeltRayManager meltRays;
    [SerializeField] private GateManager gate;

    public static RoundManager Instance { get; private set; }

    private readonly Dictionary<ulong, int> wins = new(); // By side
    private readonly List<PlayerNetworkController> fighters = new();
    private readonly HashSet<PlayerNetworkController> entrants = new(); // Who was there when the match started. Everyone else watches
    private readonly CigarettePot pot = new();
    private int wonCigarettes; // By whoever won the match
    private readonly HashSet<ulong> sides = new();
    private readonly HashSet<ulong> aliveSides = new();
    private readonly HashSet<ulong> lastAliveSides = new(); // One tick ago
    private readonly Dictionary<ulong, float> diedAt = new(); // In this round
    private readonly HashSet<ulong> tiedSides = new(); // Only they fight on. Nobody when it's a normal round
    private ulong winner; // Of the last round
    private bool hasWinner;
    private float cleaningTime;
    private bool isWon; // The match, and not just over because everyone else left
    private bool hasVanished;
    private bool hasShownScore;
    private bool hasDealt;
    private float lastPick; // When the last one chose his card
    private float nextRoundAt; // The next round, once the gate is open. 0 until everyone has picked
    private readonly List<PlayerCardController> pickers = new(); // Everyone who lost, in the order the board has them
    private readonly HashSet<PlayerCardController> donePickers = new();
    private RoundPhase phase = RoundPhase.Alone;
    private int round;
    private float phaseTime; // Seconds since it began
    private ulong lastSide; // The one that's left
    private bool isCountingDummies; // To try it out alone
    private bool isHostWatching; // Only bots fight
    private readonly List<float> roundTimes = new(); // Seconds each one took
    private float fightStart;

    public RoundPhase GetPhase() { return phase; }
    public int GetRound() { return round; }
    public int CountSidesLeft() { return aliveSides.Count; }
    public int CountAllSides() { return sides.Count; }
    public bool IsSuddenDeath() { return tiedSides.Count > 0; }
    public bool IsBetweenRounds() { return phase == RoundPhase.Break && round > 0 && !IsSuddenDeath(); }
    public bool IsMatchWon() { return phase == RoundPhase.Over && isWon; }
    public float GetFightTime() { return Time.time - fightStart; }
    public IReadOnlyDictionary<ulong, int> GetWins() { return wins; }
    public bool IsCountingDummies() { return isCountingDummies; }
    public void SetCountingDummies(bool isCounting) { isCountingDummies = isCounting; }

    public bool IsHostWatching() { return isHostWatching; }
    public IReadOnlyList<float> GetRoundTimes() { return roundTimes; }

    // Takes whoever hosts out of the match, or puts him back in
    public void SetHostWatching(bool isWatching)
    {
        isHostWatching = isWatching;
        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            if (!player.IsPlayedHere()) continue;

            HealthController health = player.GetHealthController();
            if (isWatching)
            {
                player.GetWeaponController().TakeAway();
                health.SitOut();
                player.GetPlayerController().StayOut();
                continue;
            }

            health.SetRespawning(phase == RoundPhase.Alone);
            if (phase == RoundPhase.Alone) health.Revive(); // Otherwise he joins the next match
        }
    }

    void Awake() { Instance = this; }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // The others never came
    private void LetAlonePlay()
    {
        foreach (PlayerNetworkController fighter in fighters)
        {
            HealthController health = fighter.GetHealthController();
            if (!health.IsDead() || health.IsRespawning()) continue;

            health.SetRespawning(true);
            health.Revive();
        }
    }

    // Nobody shows until the first round starts
    public void SitEveryoneOut()
    {
        CountSides();
        foreach (PlayerNetworkController fighter in fighters)
        {
            if (fighter.GetWeaponController() != null) fighter.GetWeaponController().TakeAway();
            fighter.GetHealthController().SitOut();
            fighter.GetPlayerController().StayOut();
        }
    }

    // Everyone for himself. This is the only place that would know about teams
    private static ulong GetSide(PlayerNetworkController fighter) { return fighter.NetworkObjectId; }

    // The first round makes everyone appear. Someone who comes in the middle of a match watches until it is over
    public static bool HasToWait(Component player)
    {
        if (Instance == null) return false;

        bool isMatchComing = LobbyPlayer.All.Count >= 2 || Instance.phase != RoundPhase.Alone;
        return isMatchComing && !player.TryGetComponent(out PlayerDummyController _);
    }

    void FixedUpdate()
    {
        NetworkManager network = NetworkManager.Singleton;
        if (network == null || !network.IsServer || !hatchManager.IsSpawned) return;

        CountSides();
        phaseTime += Time.fixedDeltaTime;
        if (phase != RoundPhase.Alone && phase != RoundPhase.Over && sides.Count < 2)
        {
            gate.Cancel(); // Nobody is left to pick
            EndMatch();
            return;
        }

        switch (phase)
        {
            case RoundPhase.Alone:
                if (sides.Count >= 2) StartMatch();
                else if (phaseTime >= config.aloneTime) LetAlonePlay();
                break;
            case RoundPhase.Break:
                if (IsBetweenRounds()) RunPicking();
                else if (phaseTime >= GetBreakTime()) StartRound();
                break;
            case RoundPhase.Arriving:
                if (phaseTime >= arrival.GetTotalTime()) StartFighting();
                break;
            case RoundPhase.Fighting:
                if (aliveSides.Count <= 1) Settle();
                break;
            case RoundPhase.Settling:
                WatchLastSide();
                break;
            case RoundPhase.Over:
                if (isWon) RunGate(config.quietBreakTime);
                if (phaseTime >= GetEndTime()) Leave();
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
            if (isHostWatching && player.IsPlayedHere()) continue;
            if (phase != RoundPhase.Alone && !entrants.Contains(player)) continue;

            fighters.Add(player);
            sides.Add(GetSide(player));
            if (!player.GetHealthController().IsDead()) aliveSides.Add(GetSide(player));
        }

        foreach (ulong side in lastAliveSides)
        {
            if (!aliveSides.Contains(side)) diedAt[side] = Time.time;
        }

        lastAliveSides.Clear();
        lastAliveSides.UnionWith(aliveSides);
    }

    private float GetBreakTime() { return round == 0 ? config.startTime : config.suddenDeathTime; }

    private float GetCleaningTime() { return cleaningTime > 0f ? cleaningTime + config.afterCleaningTime : config.quietBreakTime; }
    private float GetEndTime() { return isWon ? config.quietBreakTime + GetScoreEnd(true) + gate.GetConfig().GetOpeningTime() : config.endTime; }

    // From when whoever is left disappears until everyone has read the score
    private float GetScoreEnd(bool isFinal)
    {
        GateConfig times = gate.GetConfig();
        return times.vanishTime + times.emptyTime + times.GetScoreTime(isFinal);
    }

    // The score, then a card for everyone who lost. It takes as long as they need
    private void RunPicking()
    {
        RunGate(GetCleaningTime());
        if (!hasDealt)
        {
            if (phaseTime >= GetCleaningTime() + GetScoreEnd(false)) DealCards();
            return;
        }

        if (nextRoundAt == 0f)
        {
            if (IsAnyoneStillPicking()) lastPick = phaseTime;
            if (phaseTime < lastPick + gate.GetConfig().afterPickTime) return;

            gate.EndPicking();
            nextRoundAt = phaseTime + gate.GetConfig().putAwayTime + gate.GetConfig().GetOpeningTime();
        }

        if (phaseTime >= nextRoundAt) StartRound();
    }

    private void DealCards()
    {
        hasDealt = true;
        lastPick = phaseTime;
        pickers.Clear();
        donePickers.Clear();
        List<ScoreData> names = new();
        List<ScoreData> scores = ListFighters();
        for (int i = 0; i < fighters.Count; i++)
        {
            if (hasWinner && winner == GetSide(fighters[i])) continue;

            PlayerCardController cards = fighters[i].GetCardController();
            cards.Deal();
            pickers.Add(cards);
            names.Add(scores[i]);
        }

        gate.StartPicking(names.ToArray());
    }

    // Also tells the board who is done. Whoever left doesn't hold anyone up
    private bool IsAnyoneStillPicking()
    {
        bool isAnyone = false;
        for (int i = 0; i < pickers.Count; i++)
        {
            bool isPicking = pickers[i] != null && pickers[i].IsSpawned && pickers[i].HasToPick();
            isAnyone |= isPicking;
            if (!isPicking && donePickers.Add(pickers[i])) gate.MarkPicked(i);
        }

        return isAnyone;
    }

    // Whoever is left disappears, and then everyone sees the score
    private void RunGate(float startsAt)
    {
        if (phaseTime >= startsAt && !hasVanished)
        {
            hasVanished = true;
            foreach (PlayerNetworkController fighter in fighters)
            {
                if (!fighter.GetHealthController().IsDead()) fighter.GetPlayerController().Vanish();
            }
        }

        GateConfig times = gate.GetConfig();
        if (hasShownScore || phaseTime < startsAt + times.vanishTime + times.emptyTime) return;

        hasShownScore = true;
        gate.ShowScore(ListScores(), round, phase == RoundPhase.Over, wonCigarettes);
    }

    private ScoreData[] ListScores()
    {
        List<ScoreData> scores = ListFighters();
        scores.Sort((a, b) => a.wins != b.wins ? b.wins.CompareTo(a.wins) : b.isWinner.CompareTo(a.isWinner));
        return scores.ToArray();
    }

    // In the same order as they are in the list
    private List<ScoreData> ListFighters()
    {
        List<ScoreData> scores = new();
        int bots = 0;
        foreach (PlayerNetworkController fighter in fighters)
        {
            bool isBot = fighter.TryGetComponent(out PlayerDummyController _);
            if (isBot) bots++;
            wins.TryGetValue(GetSide(fighter), out int count);
            string shownName = isBot ? "BOT " + bots : fighter.GetComponent<PlayerNameController>().GetName();
            Color32 color = fighter.GetPlayerController().GetLook().colors[(int)LookColor.Jumpsuit];
            scores.Add(new ScoreData { name = shownName, color = color, wins = (byte)count, isWinner = hasWinner && winner == GetSide(fighter) });
        }

        return scores;
    }

    private void SetPhase(RoundPhase newPhase)
    {
        phase = newPhase;
        phaseTime = 0f;
        hasVanished = false;
        hasShownScore = false;
        hasDealt = false;
        nextRoundAt = 0f;
    }

    #region MATCH
    // Drops the match that's running. The next one starts when there are enough people
    public void StartOver()
    {
        pot.GiveBack(false);
        tiedSides.Clear();
        wins.Clear();
        TakeCards();
        roundTimes.Clear();
        meltRays.StopCleaning();
        gate.Cancel();
        isWon = false;
        round = 0;
        SetPhase(RoundPhase.Alone);
        hatchManager.StopTimer();
    }

    // Whoever hosts takes everyone back to the cells. After the end of a match, nothing is left to give back
    public void CallOff() { pot.GiveBack(true); }

    private void StartMatch()
    {
        entrants.Clear();
        entrants.UnionWith(fighters);
        wonCigarettes = 0;
        if (ConnectionManager.Instance.IsFromMenu()) pot.Open(fighters, CigaretteManager.Instance.GetConfig());

        wins.Clear();
        TakeCards();
        tiedSides.Clear();
        hasWinner = false;
        isWon = false;
        hatchManager.StopTimer();
        round = 0;
        SetPhase(RoundPhase.Break);
    }

    // They only last for one match
    private static void TakeCards()
    {
        foreach (PlayerNetworkController player in PlayerNetworkController.All) player.GetCardController().TakeAll();
    }

    // Whoever is still here, also when everyone else left
    private void EndMatch()
    {
        hatchManager.StopTimer();
        wonCigarettes = pot.PayOut(FindMatchWinner());
        SetPhase(RoundPhase.Over);
        Debug.Log("Match over after round " + round);
    }

    // Or the last one who didn't leave
    private PlayerNetworkController FindMatchWinner()
    {
        foreach (PlayerNetworkController fighter in fighters)
        {
            if (!isWon || winner == GetSide(fighter)) return fighter;
        }

        return null;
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
            health.Revive(); // Also whoever disappeared
        }
    }
    #endregion

    #region ROUND
    // Bodies and blood stay for the whole match
    private void StartRound()
    {
        bool isSuddenDeath = tiedSides.Count > 0;
        tiedSides.IntersectWith(sides); // Someone may have left
        if (isSuddenDeath && tiedSides.Count == 1)
        {
            foreach (ulong side in tiedSides) lastSide = side;
            Win(lastSide);
            return;
        }

        if (tiedSides.Count == 0)
        {
            round++;
            meltRays.StopCleaning();
            DroppedObject.ClearAll(); // Whatever got away
        }

        PlaceFighters();
        diedAt.Clear();
        SetPhase(RoundPhase.Arriving);
        Debug.Log((tiedSides.Count > 0 ? "Sudden death in round " : "Round ") + round);
    }

    private void StartFighting()
    {
        if (tiedSides.Count == 0)
        {
            hatchManager.StartRound(round);
            fightStart = Time.time;
        }

        MarkWinner(hasWinner ? winner : 0);
        SetPhase(RoundPhase.Fighting);
    }

    private void PlaceFighters()
    {
        List<Vector2> places = LevelManager.ListSpawnPoints();
        int next = 0;
        foreach (PlayerNetworkController fighter in fighters)
        {
            if (tiedSides.Count > 0 && !tiedSides.Contains(GetSide(fighter))) continue;

            if (next % places.Count == 0) Shuffle(places);
            Place(fighter, places[next % places.Count]);
            next++;
        }
    }

    private void Place(PlayerNetworkController fighter, Vector2 place)
    {
        HealthController health = fighter.GetHealthController();
        PlayerController player = fighter.GetPlayerController();
        PlayerWeaponController weapon = fighter.GetWeaponController();
        PlayerMoveState before = player.GetMoveState();
        bool isKeeping = config.isWinnerKeeping && hasWinner && winner == GetSide(fighter) && !health.IsDead();

        health.SetRespawning(false);
        player.SetSpawnPosition(place);
        if (weapon != null && !isKeeping) weapon.TakeAway();
        health.Revive();
        if (weapon != null && isKeeping) weapon.GiveBack(before);
        if (weapon != null && !weapon.HasWeapon() && fighter.GetCardController().TryGetContraband(out WeaponID smuggled)) weapon.Give(smuggled);
        player.Arrive();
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

    // Whoever died with the last one, or almost
    private void EndInTie()
    {
        float last = 0f;
        foreach (float time in diedAt.Values) last = Mathf.Max(last, time);

        tiedSides.Clear();
        foreach (KeyValuePair<ulong, float> death in diedAt)
        {
            if (last - death.Value < config.tieTime && sides.Contains(death.Key)) tiedSides.Add(death.Key);
        }

        hasWinner = false;
        Debug.Log("Round " + round + " is a tie between " + tiedSides.Count);
        StartBreak();
    }

    private void Win(ulong side)
    {
        wins.TryGetValue(side, out int count);
        wins[side] = count + 1;
        roundTimes.Add(Time.time - fightStart);
        winner = side;
        hasWinner = true;
        tiedSides.Clear();
        Debug.Log("Round " + round + " goes to " + side + ", who has " + wins[side] + ", after " + roundTimes[^1].ToString("0") + " seconds");

        isWon = wins[side] >= config.roundsToWin;
        if (isWon) EndMatch();
        else StartBreak();
    }

    // For everyone with the Snitch card
    private void MarkWinner(ulong marked)
    {
        foreach (PlayerNetworkController fighter in fighters)
        {
            PlayerCardController cards = fighter.GetCardController();
            if (cards.Count(CardID.Snitch) > 0) cards.MarkPlayerRpc(marked == GetSide(fighter) ? 0 : marked);
        }
    }

    private void StartBreak()
    {
        MarkWinner(0);
        hatchManager.StopTimer();
        cleaningTime = tiedSides.Count == 0 ? meltRays.Clean(config.breakTime) : 0f; // Sudden death needs what's lying there
        SetPhase(RoundPhase.Break);
    }
    #endregion
}
