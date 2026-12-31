using Unity.Netcode;
using UnityEngine;

/// <summary>
/// Makes the crowd heard. The server decides how excited they are, because only it knows the round. Everyone hears the deaths they see.
/// </summary>
public class CrowdManager : NetworkBehaviour
{
    [Header("References")]
    [SerializeField] private CrowdConfig config;
    [SerializeField] private AudioConfig audioConfig;
    [SerializeField] private RoundManager rounds;

    private const float SmallestStep = 0.02f; // Anything less isn't worth sending

    private readonly NetworkVariable<float> excitement = new();
    private AudioSource[] loops;
    private float shown;
    private float surgeUntil;

    public float GetShownExcitement() { return shown; }

    void Start()
    {
        shown = 0f;
        surgeUntil = 0f;
        loops = new AudioSource[config.layers.Length];
        for (int i = 0; i < loops.Length; i++) loops[i] = AudioManager.Instance.StartSilentLoop(config.layers[i].sound);
        PlayerController.OnAnyoneDied += Surge;
    }

    public override void OnDestroy()
    {
        PlayerController.OnAnyoneDied -= Surge;
        if (AudioManager.Instance != null) StopLoops();
        base.OnDestroy();
    }

    private void StopLoops()
    {
        foreach (AudioSource loop in loops)
        {
            if (loop != null) AudioManager.Instance.StopOne(loop, audioConfig.ambienceFadeTime);
        }
    }

    private void Surge() { surgeUntil = Time.time + config.surgeTime; }

    #region SERVER
    void FixedUpdate()
    {
        if (!IsSpawned || !IsServer) return;

        float wanted = FindExcitement();
        if (Mathf.Abs(wanted - excitement.Value) >= SmallestStep) excitement.Value = wanted;
    }

    private float FindExcitement()
    {
        if (rounds.IsSuddenDeath()) return 1f;
        if (rounds.IsBetweenRounds()) return config.cleaning;
        if (rounds.IsMatchWon()) return config.matchWon;

        RoundPhase phase = rounds.GetPhase();
        if (phase == RoundPhase.Settling || phase == RoundPhase.Over) return config.afterFight;
        if (phase != RoundPhase.Fighting) return config.calm;

        int all = rounds.CountAllSides();
        int left = rounds.CountSidesLeft();
        if (all <= 2) return Mathf.Lerp(config.calm, 1f, rounds.GetFightTime() / config.duelTime);
        if (left <= 2) return 1f;

        return Mathf.Lerp(config.calm, config.mostBeforeLastTwo, (all - left) / (all - 2f));
    }
    #endregion

    #region EVERY MACHINE
    private float GetChangeTime(float wanted)
    {
        if (wanted > shown) return config.riseTime;
        return wanted < config.calm ? config.hushTime : config.fallTime;
    }

    void Update()
    {
        float wanted = Time.time < surgeUntil ? Mathf.Max(config.surge, excitement.Value) : excitement.Value;
        shown = Mathf.MoveTowards(shown, wanted, Time.deltaTime / GetChangeTime(wanted));

        for (int i = 0; i < loops.Length; i++)
        {
            if (loops[i] == null) continue;

            CrowdLayer layer = config.layers[i];
            float share = Mathf.InverseLerp(layer.excitement.Min, layer.excitement.Max, shown);
            AudioManager.Instance.SetLoudness(loops[i], Mathf.Lerp(layer.quietest, 1f, share));
        }
    }
    #endregion
}
