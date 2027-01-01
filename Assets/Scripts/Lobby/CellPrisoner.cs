using System.Collections;
using UnityEngine;

/// <summary>
/// A player's prisoner in a cell of the menu. The one in your own cell also smokes, gets up and sits down.
/// </summary>
[RequireComponent(typeof(PrisonerView))]
public class CellPrisoner : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerLookConfig looks;
    [SerializeField] private BodyPartData cigarette;

    [Header("Only In Your Own Cell")]
    [SerializeField] private GameObject frontBody;
    [SerializeField] private PrisonerSideView side;
    [SerializeField] private LighterFlame lighter;
    [SerializeField] private FloorCigarette floorCigarette;
    [SerializeField] private MenuConfig config;
    [SerializeField] private PrisonerPoseData boardPose; // Holding his name in front of him

    private const float SeatDepth = 9f; // Pixels his feet are in front of him while he sits
    private const float HandTime = 0.28f; // Seconds to his mouth
    private static readonly Vector2 AtMouth = new(35f, -150f); // See PrisonerPoseData
    private static readonly Vector2 ThrownOut = new(62f, 100f);

    private PrisonerView view;
    private PrisonerLook look;
    private PrisonerLook worn; // Without what's in the way while you customize him
    private ShownClothes clothes;
    private bool isPartly;
    private bool isShown;
    private bool isTurned; // Standing still, seen from the side
    private BodySegment[] glowing = System.Array.Empty<BodySegment>();

    public bool IsSmoking { get; private set; } // One he lit himself, not one that is part of his look

    public void Show(PrisonerLook newLook, PrisonerPoseData pose, bool isSmoking)
    {
        look = newLook;
        isPartly = false;
        IsSmoking = isSmoking && looks.parts.Get(LookSlot.Face_Accessory, look.parts[(int)LookSlot.Face_Accessory]) != cigarette;
        gameObject.SetActive(true);
        PrisonerLook worn = IsSmoking ? AddCigarette(look) : look;
        if (isShown)
        {
            view.SetLook(worn);
            view.SetPose(pose);
        }
        else
        {
            view = GetComponent<PrisonerView>();
            view.Show(worn, pose);
            isShown = true;
        }

        if (side == null) return;

        isTurned = false;
        ShowSide(false);
        side.gameObject.SetActive(false);
        Rest(0f);
        SetGlow(System.Array.Empty<BodySegment>());
    }

    // Pixels from the middle of the world, where his body's center is
    public void SetPlace(Vector2 place) { transform.position = place * PixelScale.UnitsPerPixel; }

    // Whatever his hands were doing
    public void Rest(float time)
    {
        view.RestHand(true, time);
        view.RestHand(false, time);
        lighter.PutOut();
    }

    private void ShowSide(bool isSide)
    {
        frontBody.SetActive(!isSide);
        side.SetVisible(isSide);
    }

    private PrisonerLook AddCigarette(PrisonerLook bare)
    {
        PrisonerLook smoking = new() { parts = (byte[])bare.parts.Clone(), colors = bare.colors };
        for (int number = 1; number <= looks.parts.Count(LookSlot.Face_Accessory); number++)
        {
            if (looks.parts.Get(LookSlot.Face_Accessory, number) == cigarette) smoking.parts[(int)LookSlot.Face_Accessory] = (byte)number;
        }

        return smoking;
    }

    #region CUSTOMIZING
    // Changes his clothes on the spot
    public void Wear(PrisonerLook newLook)
    {
        look = newLook;
        isPartly = false;
        view.SetLook(look);
        if (isTurned) side.SetLook(look);
    }

    // The rest of it is see-through
    public void WearPartly(PrisonerLook newLook, PrisonerLook newWorn, ShownClothes newClothes)
    {
        look = newLook;
        worn = newWorn;
        clothes = newClothes;
        isPartly = true;
        view.SetLookPartly(look, worn, clothes);
        if (isTurned) side.SetLookPartly(look, worn, clothes);
    }

    public void SetGlow(BodySegment[] segments)
    {
        glowing = segments;
        view.SetGlow(segments);
        if (isTurned) side.SetGlow(segments);
    }

    // To the side, and back to you
    public void Turn()
    {
        if (isTurned) FaceFront();
        else StartCoroutine(TurnRoutine());
    }

    public void FaceFront()
    {
        isTurned = false;
        ShowSide(false);
        side.gameObject.SetActive(false);
    }

    private IEnumerator TurnRoutine()
    {
        isTurned = true;
        side.Prepare(look, PlayerState.Idle, -1f);
        if (isPartly) side.SetLookPartly(look, worn, clothes);
        side.SetGlow(glowing);
        yield return null; // It has to stand first

        if (isTurned) ShowSide(true);
    }

    // Both hands to where the board will be
    public void ReachForBoard(float time)
    {
        Vector2 angles = new(boardPose.upperArm, boardPose.forearm);
        view.MoveHand(true, angles, time);
        view.MoveHand(false, angles, time);
    }

    public void SetPose(PrisonerPoseData pose)
    {
        view.SetPose(pose);
        Rest(0f);
    }

    public void HoldBoard() { SetPose(boardPose); }
    #endregion

    #region SMOKING
    // Takes it out of his mouth, and flicks it from his fingers
    public IEnumerator Flick(Vector2 landing)
    {
        const float throwTime = 0.16f; // Seconds

        view.MoveHand(false, AtMouth, HandTime);
        yield return new WaitForSeconds(HandTime + 0.14f);

        IsSmoking = false;
        view.SetLook(look);
        view.MoveHand(false, ThrownOut, throwTime);
        for (float time = 0f; time < throwTime; time += Time.deltaTime)
        {
            floorCigarette.Hold(view.GetHand(false));
            yield return null;
        }

        floorCigarette.Flick(view.GetHand(false), landing);
        yield return new WaitForSeconds(0.12f);
        view.RestHand(false, HandTime);
        yield return new WaitForSeconds(HandTime);
    }

    public IEnumerator LightUp()
    {
        if (IsSmoking || looks.parts.Get(LookSlot.Face_Accessory, look.parts[(int)LookSlot.Face_Accessory]) == cigarette) yield break;

        view.MoveHand(false, AtMouth, HandTime);
        yield return new WaitForSeconds(HandTime);

        IsSmoking = true;
        view.SetLook(AddCigarette(look));
        yield return new WaitForSeconds(0.2f);
        yield return lighter.Burn(view.GetHand(false), 0.6f);

        view.RestHand(false, HandTime * 1.4f);
    }
    #endregion

    #region MOVING
    // Off his bed and over there, then he turns to you
    public IEnumerator GetUp(Vector2 to, PrisonerPoseData standing)
    {
        side.Prepare(look, PlayerState.Crouching, -1f);
        yield return new WaitForSeconds(config.riseTime); // Still seen from the front

        ShowSide(true);
        side.SetState(PlayerState.Idle, 0f);
        yield return MoveOverFeet(-SeatDepth, 0f, config.getUpLoudness);
        yield return Walk(to);

        yield return new WaitForSeconds(0.14f);
        view.SetPose(standing);
        ShowSide(false);
        side.gameObject.SetActive(false);
    }

    // Walks up to it, turns around and sits down
    public IEnumerator SitDown(Vector2 bed, PrisonerPoseData sitting)
    {
        side.Prepare(look, PlayerState.Idle, 1f);
        ShowSide(true);
        yield return new WaitForSeconds(0.08f);
        yield return Walk(bed + Vector2.left * SeatDepth);

        yield return new WaitForSeconds(0.1f);
        side.SetFacing(-1f);
        yield return new WaitForSeconds(0.1f);
        side.SetState(PlayerState.Crouching, 0f);
        yield return MoveOverFeet(SeatDepth, config.sitDownDelay, config.sitDownLoudness);

        view.SetPose(sitting);
        ShowSide(false);
        side.gameObject.SetActive(false);
    }

    // His feet stay where they are while the rest of him goes up or down
    private IEnumerator MoveOverFeet(float distance, float soundDelay, float loudness)
    {
        bool hasSounded = false;
        Vector2 start = (Vector2)transform.position / PixelScale.UnitsPerPixel;
        for (float time = 0f; time < config.riseTime; time += Time.deltaTime)
        {
            if (!hasSounded && time >= soundDelay)
            {
                hasSounded = true;
                AudioManager.Instance.PlayAt(config.bodySound, transform.position, loudness);
            }

            SetPlace(start + Vector2.right * Mathf.Round(distance * side.GetBlend(time)));
            yield return null;
        }

        SetPlace(start + Vector2.right * distance);
    }

    private IEnumerator Walk(Vector2 to)
    {
        Vector2 place = (Vector2)transform.position / PixelScale.UnitsPerPixel;
        side.SetState(PlayerState.Jogging, Mathf.Sign(to.x - place.x) * config.walkSpeed);
        bool wasFrontUp = IsFrontUp();
        while (Mathf.Abs(place.x - to.x) > 0.01f)
        {
            place = Vector2.MoveTowards(place, to, config.walkSpeed * Time.deltaTime);
            SetPlace(new Vector2(to.x + Mathf.Round(place.x - to.x), place.y));
            if (IsFrontUp() != wasFrontUp) Step(config.stepLoudness); // One foot lands when the other comes up
            wasFrontUp = IsFrontUp();
            yield return null;
        }

        SetPlace(to);
        side.SetState(PlayerState.Idle, 0f);
        Step(config.lastStepLoudness);
    }

    private bool IsFrontUp() { return Mathf.Cos(side.GetRunPhase()) > 0f; } // As in a fight
    private void Step(float loudness) { AudioManager.Instance.PlayAt(config.stepSound, transform.position, loudness); }
    #endregion
}
