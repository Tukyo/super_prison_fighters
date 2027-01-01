using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Throws the cards someone can choose from onto the board, and lets him pick one with the mouse, the keyboard or a gamepad. It sits in
/// the middle of the gate's screen.
/// </summary>
public class CardPicker : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CardConfig config;
    [SerializeField] private CardView cardPrefab;
    [SerializeField] private SwingTrail dust; // The gate's, which updates it

    private const float OffScreen = 640f; // Pixels from the middle
    private const float StickPress = 0.5f; // How far it has to go to count
    private const float MouseMove = 0.5f; // Pixels on the monitor
    private const int Order = 50; // In front of the gate

    private readonly List<CardView> cards = new();
    private readonly List<float> rolls = new(); // How crooked each one lies
    private int pointed = -1; // The one he points at
    private Vector2 lastMouse;
    private bool wasSteering;
    private bool isLayerOpen;
    private AudioSource moveLoop; // Null while nobody is choosing
    private float moveLoudness;

    private InputAction navigateAction;
    private InputAction submitAction;
    private InputAction pointAction;
    private InputAction clickAction;
    private InputAction tiltAction;

    void Start()
    {
        navigateAction = InputManager.Get("Cards/Navigate");
        submitAction = InputManager.Get("Cards/Submit");
        pointAction = InputManager.Get("Cards/Point");
        clickAction = InputManager.Get("Cards/Click");
        tiltAction = InputManager.Get("Cards/Tilt");
    }

    void OnDestroy()
    {
        StopMoveSound();
        SetLayer(false);
    }

    public void Clear()
    {
        StopMoveSound();
        foreach (CardView card in cards) Destroy(card.gameObject);
        cards.Clear();
        rolls.Clear();
        SetLayer(false);
    }

    // The controls are only for the cards meanwhile
    private void SetLayer(bool isOpen)
    {
        if (isLayerOpen == isOpen || UserInterfaceManager.Instance == null) return;

        isLayerOpen = isOpen;
        if (isOpen) UserInterfaceManager.Instance.OpenLayer(UserInterfaceLayer.Cards);
        else UserInterfaceManager.Instance.CloseLayer(UserInterfaceLayer.Cards);
    }

    #region THROWING
    public IEnumerator Throw(PlayerCardController player)
    {
        Clear();
        IReadOnlyList<int> offered = player.GetOffered();
        for (int i = 0; i < offered.Count; i++)
        {
            CardView card = Instantiate(cardPrefab, transform);
            card.Create(player.GetRegistry().Get((CardID)offered[i]));
            card.SetOrder(Order + i);
            card.Place = Vector2.right * OffScreen * 2f;
            card.Show();
            cards.Add(card);
            rolls.Add(Random.Range(-config.mostRoll, config.mostRoll));
        }

        SetLayer(true);
        for (int i = 0; i < cards.Count; i++)
        {
            yield return ThrowOne(cards[i], GetSpot(i), rolls[i]);
            yield return new WaitForSeconds(config.throwPause);
        }
    }

    private Vector2 GetSpot(int place) { return new Vector2((place - (cards.Count - 1) * 0.5f) * config.spacing, config.height); }

    // Out of someone's hand in front of the screen, from the left or the right
    private IEnumerator ThrowOne(CardView card, Vector2 spot, float roll)
    {
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector2 from = new(side * OffScreen, Random.Range(-260f, -60f));
        AudioManager.Instance.Play(config.throwSound);
        for (float passed = 0f; passed < config.throwTime; passed += Time.deltaTime)
        {
            float share = passed / config.throwTime;
            float slowing = 1f - (1f - share) * (1f - share);
            card.Place = Vector2.Lerp(from, spot, slowing) + Vector2.up * (Mathf.Sin(share * Mathf.PI) * 46f);
            card.Roll = roll + side * config.throwRoll * (1f - slowing);
            card.Scale = Mathf.Lerp(config.throwSize, 1f, share * share);
            card.Lift = 40f * (1f - share * share);
            card.Show();
            yield return null;
        }

        card.Place = spot;
        card.Roll = roll;
        card.Scale = 1f;
        card.Lift = 0f;
        card.Show();
        AudioManager.Instance.Play(config.landSound);
        Vector2 bottom = (Vector2)transform.position + (spot + Vector2.down * CardView.Size.y * 0.5f) * PixelScale.UnitsPerPixel;
        dust.Kick(bottom, -1f, config.throwDust, 70f);
        dust.Kick(bottom, 1f, config.throwDust, 70f);
    }
    #endregion

    #region CHOOSING
    public IEnumerator Choose(PlayerCardController player)
    {
        pointed = -1;
        lastMouse = pointAction.ReadValue<Vector2>();
        wasSteering = true; // Whatever he still holds from the fight doesn't count
        while (true)
        {
            while (!TryPick())
            {
                float fastest = 0f;
                for (int i = 0; i < cards.Count; i++) fastest = Mathf.Max(fastest, Turn(i));
                FollowMovement(fastest);
                yield return null;
            }

            StopMoveSound();

            int picked = pointed;
            player.Choose(picked);
            if (player.HasToPick()) // Another one, out of a loaded deck
            {
                yield return Pocket(picked);
                continue;
            }

            SetLayer(false);
            yield return Keep(picked);
            yield break;
        }
    }

    // His already, and the others move together
    private IEnumerator Pocket(int picked)
    {
        AudioManager.Instance.Play(config.chooseSound);
        CardView taken = cards[picked];
        PlayLeaving(taken);
        taken.SetOrder(Order + cards.Count);
        cards.RemoveAt(picked);
        rolls.RemoveAt(picked);
        pointed = -1;

        List<Vector2> starts = new();
        foreach (CardView card in cards) starts.Add(card.Place);
        Vector2 from = taken.Place;
        for (float passed = 0f; passed < config.chooseTime; passed += Time.deltaTime)
        {
            float share = passed / config.chooseTime;
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].Place = Vector2.Lerp(starts[i], GetSpot(i), Mathf.SmoothStep(0f, 1f, share));
                cards[i].Show();
            }

            taken.Place = from + Vector2.down * (share * share * OffScreen);
            taken.Scale = 1f + share * 0.35f;
            taken.Lift = config.liftHeight + share * 40f;
            taken.Show();
            yield return null;
        }

        Destroy(taken.gameObject);
    }

    // True once he picks the one he points at
    private bool TryPick()
    {
        int before = pointed;
        Vector2 mouse = pointAction.ReadValue<Vector2>();
        bool isMouseOn = FindUnder(mouse) >= 0;
        bool isClicked = clickAction.WasPressedThisFrame() && isMouseOn;
        bool isMouseMoved = (mouse - lastMouse).sqrMagnitude > MouseMove * MouseMove; // Never true for a window that has no mouse
        if (isMouseMoved || isClicked) pointed = FindUnder(mouse);
        lastMouse = mouse;

        float steering = navigateAction.ReadValue<Vector2>().x;
        bool isSteering = Mathf.Abs(steering) > StickPress;
        if (isSteering && !wasSteering) pointed = pointed < 0 ? (steering > 0f ? 0 : cards.Count - 1) : Mathf.Clamp(pointed + (steering > 0f ? 1 : -1), 0, cards.Count - 1);
        wasSteering = isSteering;

        if (pointed >= 0 && pointed != before) AudioManager.Instance.Play(config.pointSound);
        return pointed >= 0 && (isClicked || submitAction.WasPressedThisFrame());
    }

    private Vector2 GetFromMiddle(Vector2 mouse)
    {
        Vector2 world = CameraManager.Instance.GetCameraController().GetWorldPoint(mouse);
        return (world - (Vector2)transform.position) / PixelScale.UnitsPerPixel;
    }

    private int FindUnder(Vector2 mouse)
    {
        Vector2 point = GetFromMiddle(mouse);
        for (int i = 0; i < cards.Count; i++)
        {
            if (cards[i].IsUnder(point)) return i;
        }

        return -1;
    }

    // The one he points at comes up and follows the mouse, or the right stick. Returns how far it moved, where 1 is from flat to fully tilted
    private float Turn(int place)
    {
        CardView card = cards[place];
        bool isPointed = place == pointed;
        Vector2 wanted = Vector2.zero;
        if (isPointed)
        {
            Vector2 stick = tiltAction.ReadValue<Vector2>();
            Vector2 away = GetFromMiddle(lastMouse) - card.Place;
            bool isMouseOn = card.IsUnder(GetFromMiddle(lastMouse));
            if (isMouseOn) wanted = new Vector2(away.x / (CardView.Size.x * 0.5f), away.y / (CardView.Size.y * 0.5f));
            if (stick.sqrMagnitude > 0.02f) wanted = stick;
        }

        Vector2 lastTilt = card.Tilt;
        float lastLift = card.Lift;
        float share = 1f - Mathf.Exp(-config.tiltSpeed * Time.deltaTime);
        card.Tilt = Vector2.Lerp(card.Tilt, Vector2.ClampMagnitude(wanted, 1f) * config.mostTilt, share);
        card.Lift = Mathf.Lerp(card.Lift, isPointed ? config.liftHeight : 0f, share);
        card.Roll = Mathf.Lerp(card.Roll, isPointed ? 0f : rolls[place], share);
        card.Place = GetSpot(place) + Vector2.up * card.Lift;
        card.Show();

        // Coming up counts too, because without a mouse that is all it does
        return Vector2.Distance(lastTilt, card.Tilt) + Mathf.Abs(card.Lift - lastLift) / Mathf.Max(config.liftHeight, 1);
    }

    private void FollowMovement(float moved)
    {
        if (Time.deltaTime <= 0f) return;

        Vector2 place = transform.position;
        if (moveLoop == null)
        {
            moveLoop = AudioManager.Instance.StartLoop(config.moveSound, place);
            if (moveLoop == null) return;

            moveLoop.time = Random.Range(0f, moveLoop.clip.length * 0.9f);
            moveLoudness = 0f;
        }

        float wanted = Mathf.Clamp01(moved / Time.deltaTime / config.fullMoveSpeed);
        moveLoudness = Mathf.Lerp(moveLoudness, wanted, 1f - Mathf.Exp(-config.moveSoundSpeed * Time.deltaTime));
        AudioManager.Instance.SetLoop(moveLoop, place, moveLoudness, Mathf.Lerp(config.movePitch.Min, config.movePitch.Max, moveLoudness));
    }

    private void StopMoveSound()
    {
        const float fadeTime = 0.1f;
        if (moveLoop != null && AudioManager.Instance != null) AudioManager.Instance.StopOne(moveLoop, fadeTime);
        moveLoop = null;
    }

    // The others drop off the board, and his goes to the middle
    private IEnumerator Keep(int picked)
    {
        AudioManager.Instance.Play(config.chooseSound);
        for (int i = 0; i < cards.Count; i++)
        {
            if (i != picked) PlayLeaving(cards[i]);
        }

        cards[picked].SetOrder(Order + cards.Count);
        Vector2 from = cards[picked].Place;
        Vector2 middle = new(0f, config.height);
        for (float passed = 0f; passed < config.chooseTime; passed += Time.deltaTime)
        {
            float share = passed / config.chooseTime;
            for (int i = 0; i < cards.Count; i++)
            {
                if (i != picked) Fall(cards[i], GetSpot(i), rolls[i], share);
            }

            cards[picked].Tilt = Vector2.Lerp(cards[picked].Tilt, Vector2.zero, share);
            cards[picked].Place = Vector2.Lerp(from, middle, Mathf.SmoothStep(0f, 1f, share));
            cards[picked].Lift = config.liftHeight * (1f - share);
            cards[picked].Show();
            yield return null;
        }

        CardView kept = cards[picked];
        cards.Remove(kept);
        Clear();
        cards.Add(kept);
        kept.Place = middle;
        kept.Tilt = Vector2.zero;
        kept.Lift = 0f;
        kept.Show();
    }

    // From where it lies, so two at once are apart
    private void PlayLeaving(CardView card) { AudioManager.Instance.PlayAt(config.leaveSound, card.transform.position, 1f); }

    private static void Fall(CardView card, Vector2 spot, float roll, float share)
    {
        card.Tilt = Vector2.zero;
        card.Lift = 10f;
        card.Place = spot + Vector2.down * (share * share * OffScreen);
        card.Roll = roll + Mathf.Sign(roll) * share * share * 40f;
        card.Show();
    }

    // Into his pocket, below the screen
    public IEnumerator PutAway(float time)
    {
        if (cards.Count > 0) PlayLeaving(cards[0]);
        for (float passed = 0f; passed < time && cards.Count > 0; passed += Time.deltaTime)
        {
            float share = passed / time;
            cards[0].Place = new Vector2(0f, config.height - share * share * OffScreen);
            cards[0].Scale = 1f + share * 0.35f;
            cards[0].Lift = share * 40f;
            cards[0].Show();
            yield return null;
        }

        Clear();
    }
    #endregion
}
