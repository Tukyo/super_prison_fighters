using UnityEngine;

public enum HatchState
{
    Closed,
    Warning,
    Opening,
    Open,
    Closing
}

/// <summary>
/// How one hatch looks: its lights, and its doors swinging open and closed. What comes out of it is up to the HatchManager.
/// </summary>
public class ArenaHatch : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private ArenaPiece doors;
    [SerializeField] private ArenaPieceData[] doorLooks; // From closed to open
    [SerializeField] private bool isFlipped;
    [SerializeField] private ArenaLight[] lights; // These two take turns. Each is on its lamp
    [SerializeField] private ArenaLight[] specialLights;
    [SerializeField] private Transform mouth; // Things come out here, along its green arrow

    private HatchConfig config;
    private HatchState state = HatchState.Closed;
    private ArenaLight[] usedLights;
    private float stateTime; // Seconds in this state
    private int shownDoors;
    private int lastFlash;
    private bool hasDispensed; // Only the sound; the server lets the real thing out
    private float shownShare; // How far the doors are open
    private float closesFrom;

    public bool IsBusy() { return state != HatchState.Closed; }
    public Vector2 GetMouth() { return mouth.position; }
    public Vector2 GetDirection() { return mouth.up; }

    public void Open(HatchConfig newConfig, bool isSpecial)
    {
        if (IsBusy()) ShowLights(0f, 0f); // Someone else's screen can still be closing it

        config = newConfig;
        lastFlash = -1;
        hasDispensed = false;
        usedLights = isSpecial ? specialLights : lights;
        SetState(HatchState.Warning);
        ShowDoors(0f);
    }

    // Nothing comes out after all. If something already did, it just closes when it's done
    public void CallOff()
    {
        if (state == HatchState.Warning)
        {
            ShowLights(0f, 0f);
            SetState(HatchState.Closed);
        }
        else if (state == HatchState.Opening && !hasDispensed) StartClosing();
    }

    private void SetState(HatchState newState)
    {
        state = newState;
        stateTime = 0f;
    }

    void Update()
    {
        if (state == HatchState.Closed) return;

        stateTime += Time.deltaTime;
        switch (state)
        {
            case HatchState.Warning:
                Warn();
                break;
            case HatchState.Opening:
                SwingOpen();
                break;
            case HatchState.Open:
                if (stateTime >= config.openTime) StartClosing();
                break;
            case HatchState.Closing:
                SwingClosed();
                break;
        }
    }

    private void Warn()
    {
        if (stateTime >= config.warningTime)
        {
            ShowLights(config.openLight, config.openLight);
            SetState(HatchState.Opening);
            Sound(config.openSound);
            return;
        }

        // Full at once, then fades, and it's dark before the other one goes
        float flashes = config.CountFlashes(stateTime);
        float left = 1f - flashes % 1f;
        if ((int)flashes != lastFlash) Sound(config.warningSound);
        lastFlash = (int)flashes;

        bool isFirst = (int)flashes % 2 == 0;
        ShowLights(isFirst ? left * left : 0f, isFirst ? 0f : left * left);
    }

    // They fall open, and bounce back a bit at the end
    private void SwingOpen()
    {
        const float fallShare = 0.65f; // Of the time
        const float bounce = 0.25f; // How far back

        if (!hasDispensed && stateTime >= config.openingTime * config.releasePoint - config.dispenseLead)
        {
            hasDispensed = true;
            Sound(config.dispenseSound);
        }

        float progress = stateTime / config.openingTime;
        float fall = progress / fallShare;
        float back = (progress - fallShare) / (1f - fallShare);
        ShowDoors(progress < fallShare ? fall * fall : 1f - bounce * Mathf.Sin(Mathf.Clamp01(back) * Mathf.PI));
        if (progress >= 1f) SetState(HatchState.Open);
    }

    private void StartClosing()
    {
        closesFrom = shownShare;
        SetState(HatchState.Closing);
        Sound(config.closeSound);
    }

    private void SwingClosed()
    {
        float progress = stateTime / config.closingTime;
        ShowDoors(closesFrom * (1f - Mathf.Clamp01(progress)));
        if (progress < 1f) return;

        ShowLights(0f, 0f);
        SetState(HatchState.Closed);
    }

    private void Sound(SoundID id) { AudioManager.Instance.PlayAt(id, mouth.position, 1f); }

    private void ShowDoors(float share)
    {
        shownShare = share;
        int look = Mathf.RoundToInt(share * (doorLooks.Length - 1));
        if (look == shownDoors) return;

        shownDoors = look;
        doors.Set(doorLooks[look], Vector2Int.zero, isFlipped);
    }

    private void ShowLights(float first, float second)
    {
        ShowLight(usedLights[0], first);
        ShowLight(usedLights[1], second);
    }

    private static void ShowLight(ArenaLight shown, float share)
    {
        const float dark = 0.05f;

        shown.SetShare(share);
        GameObject lamp = shown.transform.parent.gameObject;
        if (lamp.activeSelf != share > dark) lamp.SetActive(share > dark);
    }
}
