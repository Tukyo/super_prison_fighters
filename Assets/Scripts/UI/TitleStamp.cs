using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The game's name on a metal plate that slams into the wall. The rubble and the blood follow the same rules as in a fight.
/// </summary>
public class TitleStamp : MonoBehaviour
{
    // One drop of the splatter, waiting for its moment
    private struct Splash
    {
        public float at; // Seconds after the hit
        public Vector2Int place;
        public Vector2 velocity;
        public int size;
    }

    [Header("References")]
    [SerializeField] private TitleStampData data;
    [SerializeField] private MenuConfig config;
    [SerializeField] private ArenaPieceData plateDrawing;
    [SerializeField] private Transform plate; // Grows from its middle, where it hits
    [SerializeField] private GameObject hole;

    private LevelPixels level;
    private float hitAt;
    private bool isSkipped;

    public bool IsFinished { get; private set; }
    public static event System.Action OnHit; // Also when it's skipped

    void Start()
    {
        level = LevelManager.GetPixels();
        System.Array.Fill(level.backdrop, true);
        plate.gameObject.SetActive(false);
        hole.SetActive(false);
    }

    public void Play() { StartCoroutine(PlayRoutine()); }

    public void Skip()
    {
        isSkipped = true;
        FadeSound();
    }

    // No more dripping
    public void Stop()
    {
        StopAllCoroutines();
        FadeSound();
    }

    private void FadeSound() { AudioManager.Instance.Stop(config.slamSound, config.slamFadeTime); }

    private IEnumerator PlayRoutine()
    {
        hitAt = Time.time + config.waitTime + config.flyTime;
        int launched = 0;
        bool hasSounded = false;

        // Works out where every chunk will land, a few each frame, so the hit itself doesn't stutter
        while (Time.time < hitAt && !isSkipped)
        {
            float progress = 1f - (hitAt - Time.time) / (config.waitTime + config.flyTime);
            int wanted = Mathf.CeilToInt(data.rubble.Length * progress);
            for (; launched < wanted; launched++) LaunchRubble(data.rubble[launched]);

            ShowFlight();
            if (!hasSounded && Time.time >= hitAt - config.slamHitTime)
            {
                AudioManager.Instance.Play(config.slamSound);
                hasSounded = true;
            }

            yield return null;
        }

        for (; launched < data.rubble.Length; launched++) LaunchRubble(data.rubble[launched]);
        Hit();
        yield return SplatterRoutine();

        while (MatterManager.Instance.HasFlights() && !isSkipped) yield return null;

        MatterManager.Instance.FinishFlights();
        IsFinished = true;
    }

    private void ShowFlight()
    {
        float left = (hitAt - Time.time) / config.flyTime;
        plate.gameObject.SetActive(left < 1f);
        plate.localScale = Vector3.one * Mathf.Lerp(1f, config.flySize, left * left);
    }

    private void Hit()
    {
        OnHit?.Invoke();
        plate.gameObject.SetActive(true);
        plate.localScale = Vector3.one;
        hole.SetActive(true);
        if (isSkipped) MatterManager.Instance.FinishFlights();
        else CameraManager.Instance.GetCameraController().Shake(config.shakeSize, config.shakeTime);

        foreach (TitleStampData.BloodSpot spot in data.bloodSpots)
        {
            LightManager.Instance.AddFlash((Vector2)spot.place * PixelScale.UnitsPerPixel);
            StartCoroutine(SprayRoutine(spot));
        }

        foreach (Vector2Int run in data.runs) StartCoroutine(RunRoutine(run));
    }

    private void LaunchRubble(TitleStampData.Rubble rubble)
    {
        float speed = -Mathf.Log(1f - Random.value * 0.98f) * config.rubbleSpeed;
        Vector2 velocity = Random.insideUnitCircle.normalized * speed + Vector2.up * config.rubbleLift;

        ClumpData clump = new()
        {
            x = (short)rubble.place.x,
            y = (short)rubble.place.y,
            velocityX = (short)MatterGrid.ToSteps(velocity.x),
            velocityY = (short)MatterGrid.ToSteps(velocity.y),
            seed = (byte)Random.Range(0, 256),
            offsets = rubble.offsets,
            colors = rubble.colors,
            blood = new ushort[rubble.colors.Length]
        };
        MatterManager.Instance.Launch(clump, hitAt);
    }

    #region BLOOD
    // Lands on the plate and the wall around it, thickest in the middle of each spot
    private IEnumerator SplatterRoutine()
    {
        List<Splash> splashes = new();
        foreach (TitleStampData.BloodSpot spot in data.bloodSpots)
        {
            for (int i = 0; i < spot.drops; i++) splashes.Add(CreateSplash(spot));
        }

        splashes.Sort((a, b) => a.at.CompareTo(b.at));
        foreach (Splash splash in splashes)
        {
            while (Time.time < hitAt + splash.at && !isSkipped) yield return null;

            Soak(splash.place, splash.velocity, splash.size);
        }
    }

    private Splash CreateSplash(TitleStampData.BloodSpot spot)
    {
        bool isClose = Random.value < 0.72f;
        float away = isClose ? (Random.value + Random.value - 1f) * 1.2f : Random.Range(0.6f, 2.3f); // Parts of its reach
        Vector2 offset = Random.insideUnitCircle.normalized * (away * spot.reach);
        bool isLate = Random.value < 0.4f;

        return new Splash
        {
            at = (Mathf.Abs(away) * 0.12f + (isLate ? Random.value * 0.7f : 0f)) * config.bloodTime,
            place = spot.place + Vector2Int.RoundToInt(offset),
            velocity = new Vector2(offset.x * 0.5f, -Mathf.Abs(offset.y) * 0.4f - spot.reach * 0.75f),
            size = 1 << Random.Range(0, 3)
        };
    }

    private void Soak(Vector2Int place, Vector2 velocity, int size)
    {
        if (!level.TryGetCell(place.x, place.y, out int cell) || !level.backdrop[cell]) return;

        int volume = size * BloodManager.Instance.GetConfig().dropVolume;
        Vector2Int steps = Vector2Int.RoundToInt(velocity * BloodStains.Steps);
        BloodManager.Instance.GetStains().Soak(cell, steps.x, steps.y, (uint)Random.Range(0, int.MaxValue), volume, BloodKind.Blood);
    }

    // Real strands that fly off and land in the rubble
    private IEnumerator SprayRoutine(TitleStampData.BloodSpot spot)
    {
        BloodConfig blood = BloodManager.Instance.GetConfig();
        for (int i = 0; i < config.strandsPerSpot; i++)
        {
            Vector2 way = Random.insideUnitCircle.normalized * config.spraySpeed.GetRandom();
            BloodManager.Instance.AddSpurt((Vector2)spot.place * PixelScale.UnitsPerPixel, way, blood.strandLength, default);
            yield return new WaitForSeconds(config.sprayTime.GetRandom());
        }
    }

    // Down the plate to its edge, and from there it drips for as long as the title shows
    private IEnumerator RunRoutine(Vector2Int place)
    {
        yield return new WaitForSeconds(config.bloodTime * Random.Range(0.3f, 1f));

        WaitForSeconds pause = new(1f / config.runSpeed.GetRandom());
        while (IsOnPlate(place + Vector2Int.down))
        {
            place += Vector2Int.down;
            Vector2Int aside = place + (Random.value < 0.5f ? Vector2Int.left : Vector2Int.right);
            if (Random.value < 0.1f && IsOnPlate(aside)) place = aside;

            Soak(place, Vector2.down, 1);
            yield return pause;
        }

        while (true)
        {
            BloodManager.Instance.AddSpurt((Vector2)(place + Vector2Int.down) * PixelScale.UnitsPerPixel, Vector2.zero, config.dripSize, default);
            yield return new WaitForSeconds(config.dripTime.GetRandom());
        }
    }

    // The drawing fills the whole screen
    private bool IsOnPlate(Vector2Int place)
    {
        Vector2Int pixel = place + plateDrawing.size / 2;
        bool isInside = pixel.x >= 0 && pixel.x < plateDrawing.size.x && pixel.y >= 0 && pixel.y < plateDrawing.size.y;
        return isInside && plateDrawing.pixels[pixel.y * plateDrawing.size.x + pixel.x] != 0;
    }
    #endregion
}
