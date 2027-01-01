using UnityEngine;

/// <summary>
/// Your own cigarettes, and what you have in the pot of the match that's running. The server says what happens to the pot.
/// </summary>
public class CigaretteManager : MonoBehaviour, IDataPersistence
{
    [Header("References")]
    [SerializeField] private CigaretteConfig config;

    public static CigaretteManager Instance { get; private set; }
    public static event System.Action OnChanged;

    private SessionManager session;
    private int owned;
    private int putIn;

    public CigaretteConfig GetConfig() { return config; }
    public int GetOwned() { return owned; }
    public int GetPutIn() { return putIn; }

    void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    void Start()
    {
        DataPersistenceManager.Instance.RegisterDataPersistenceObject(this);
        session = ConnectionManager.Instance.GetSession();
        session.OnEnded += HandleSessionEnded;
        Application.wantsToQuit += HandleWantsToQuit;
    }

    void OnDestroy()
    {
        if (Instance != this) return;

        Instance = null;
        Application.wantsToQuit -= HandleWantsToQuit;
        if (session != null) session.OnEnded -= HandleSessionEnded;
        if (DataPersistenceManager.Instance != null) DataPersistenceManager.Instance.UnregisterDataPersistenceObject(this);
    }

    public void Add(int amount) { Change(owned + amount, putIn); }

    #region POT
    // Whoever has less puts in what he has, and the prison pays the rest
    public void PutIn(int amount)
    {
        int paid = Mathf.Min(owned, amount);
        Change(owned - paid, paid);
    }

    // The match is over. Nothing for whoever didn't win
    public void Settle(int won) { Change(owned + won, 0); }

    public void TakeBack() { Change(owned + putIn, 0); }

    // No reason means you left yourself
    private void HandleSessionEnded(string reason)
    {
        if (putIn == 0) return;

        if (reason.Length == 0) Settle(0);
        else TakeBack();
    }

    // Closing the game in the middle of a match is leaving too. A crash isn't
    private bool HandleWantsToQuit()
    {
        if (putIn > 0) Settle(0);
        return true;
    }
    #endregion

    private void Change(int newOwned, int newPutIn)
    {
        owned = newOwned;
        putIn = newPutIn;
        DataPersistenceManager.Instance.SaveGame();
        OnChanged?.Invoke();
    }

    #region PERSISTENCE
    public void LoadData(GameData data)
    {
        CigaretteData saved = data.cigaretteData;
        owned = saved.hasStarted ? saved.owned + saved.putIn : config.startAmount;
        putIn = 0;
        OnChanged?.Invoke();
    }

    public void SaveData(GameData data)
    {
        data.cigaretteData.hasStarted = true;
        data.cigaretteData.owned = owned;
        data.cigaretteData.putIn = putIn;
    }
    #endregion
}
